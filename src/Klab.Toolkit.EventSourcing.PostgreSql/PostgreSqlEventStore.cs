using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;
using NpgsqlTypes;

namespace Klab.Toolkit.EventSourcing.PostgreSql;

/// <summary>
/// Persists event streams and transactional outbox messages in PostgreSQL.
/// </summary>
public sealed class PostgreSqlEventStore : IEventStore, IOutboxStore
{
    private readonly NpgsqlDataSource _dataSource;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostgreSqlEventStore"/> class.
    /// </summary>
    public PostgreSqlEventStore(NpgsqlDataSource dataSource)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        _dataSource = dataSource;
    }

    /// <summary>
    /// Creates the event store and outbox tables if they do not exist.
    /// </summary>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlCommand command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS klab_event_store_events (
                stream_id uuid NOT NULL,
                stream_version bigint NOT NULL,
                event_id uuid NOT NULL,
                event_type text NOT NULL,
                event_version integer NOT NULL,
                data jsonb NOT NULL,
                metadata jsonb NULL,
                occurred_at timestamptz NOT NULL,
                CONSTRAINT pk_klab_event_store_events PRIMARY KEY (stream_id, stream_version),
                CONSTRAINT uq_klab_event_store_events_event_id UNIQUE (event_id),
                CONSTRAINT ck_klab_event_store_events_stream_version CHECK (stream_version > 0),
                CONSTRAINT ck_klab_event_store_events_event_version CHECK (event_version > 0)
            );
            CREATE TABLE IF NOT EXISTS klab_event_store_outbox (
                message_id uuid PRIMARY KEY,
                event_type text NOT NULL,
                event_version integer NOT NULL,
                data jsonb NOT NULL,
                metadata jsonb NULL,
                occurred_at timestamptz NOT NULL,
                attempt_count integer NOT NULL DEFAULT 0,
                available_at timestamptz NOT NULL,
                lease_id uuid NULL,
                locked_until timestamptz NULL,
                published_at timestamptz NULL,
                last_error text NULL,
                CONSTRAINT ck_klab_event_store_outbox_event_version CHECK (event_version > 0),
                CONSTRAINT ck_klab_event_store_outbox_attempt_count CHECK (attempt_count >= 0)
            );
            CREATE INDEX IF NOT EXISTS ix_klab_event_store_outbox_pending
                ON klab_event_store_outbox (available_at, occurred_at)
                WHERE published_at IS NULL;
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task AppendAsync(Guid streamId, long expectedVersion, IReadOnlyCollection<EventData> events, IReadOnlyCollection<EventData>? outboxMessages = null, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(expectedVersion);
        ArgumentNullException.ThrowIfNull(events);

        if (events.Count == 0)
        {
            throw new ArgumentException("At least one event is required.", nameof(events));
        }

        await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        await using (NpgsqlCommand lockCommand = new("SELECT pg_advisory_xact_lock(hashtextextended(@stream_id, 0))", connection, transaction))
        {
            lockCommand.Parameters.AddWithValue("stream_id", streamId.ToString("D"));
            await lockCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        long actualVersion;
        await using (NpgsqlCommand versionCommand = new(
            "SELECT COALESCE(MAX(stream_version), 0) FROM klab_event_store_events WHERE stream_id = @stream_id",
            connection,
            transaction))
        {
            versionCommand.Parameters.AddWithValue("stream_id", streamId);
            actualVersion = (long)(await versionCommand.ExecuteScalarAsync(cancellationToken) ?? 0L);
        }

        if (actualVersion != expectedVersion)
        {
            throw new EventStreamConcurrencyException(streamId, expectedVersion, actualVersion);
        }

        long streamVersion = actualVersion;
        foreach (EventData @event in events)
        {
            ValidateEvent(@event);
            streamVersion++;
            await InsertEventAsync(connection, transaction, streamId, streamVersion, @event, cancellationToken);
        }

        if (outboxMessages is not null)
        {
            foreach (EventData message in outboxMessages)
            {
                ValidateEvent(message);
                await InsertOutboxMessageAsync(connection, transaction, message, cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredEvent>> ReadAsync(Guid streamId, long afterVersion = 0, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(afterVersion);

        await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlCommand command = new(
            """
            SELECT event_id, stream_id, stream_version, event_type, event_version, data::text, metadata::text, occurred_at
            FROM klab_event_store_events
            WHERE stream_id = @stream_id AND stream_version > @after_version
            ORDER BY stream_version
            """,
            connection);
        command.Parameters.AddWithValue("stream_id", streamId);
        command.Parameters.AddWithValue("after_version", afterVersion);

        List<StoredEvent> events = [];
        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            events.Add(new StoredEvent(
                reader.GetGuid(0),
                reader.GetGuid(1),
                reader.GetInt64(2),
                reader.GetString(3),
                reader.GetInt32(4),
                ParseJson(reader.GetString(5)),
                reader.IsDBNull(6) ? null : ParseJson(reader.GetString(6)),
                reader.GetFieldValue<DateTimeOffset>(7)));
        }

        return events;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OutboxMessage>> ClaimAsync(int batchSize, TimeSpan leaseDuration, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(leaseDuration, TimeSpan.Zero);

        await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
        Guid leaseId = Guid.NewGuid();
        await using NpgsqlCommand command = new(
            """
            WITH selected AS (
                SELECT message_id
                FROM klab_event_store_outbox
                WHERE published_at IS NULL
                  AND available_at <= now()
                  AND (locked_until IS NULL OR locked_until < now())
                ORDER BY occurred_at, message_id
                FOR UPDATE SKIP LOCKED
                LIMIT @batch_size
            )
            UPDATE klab_event_store_outbox AS outbox
            SET lease_id = @lease_id,
                locked_until = now() + @lease_duration,
                attempt_count = attempt_count + 1
            FROM selected
            WHERE outbox.message_id = selected.message_id
            RETURNING outbox.message_id, outbox.event_type, outbox.event_version,
                      outbox.data::text, outbox.metadata::text, outbox.occurred_at,
                      outbox.attempt_count, outbox.lease_id
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("batch_size", batchSize);
        command.Parameters.AddWithValue("lease_id", leaseId);
        command.Parameters.AddWithValue("lease_duration", leaseDuration);

        List<OutboxMessage> messages = [];
        await using (NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                messages.Add(new OutboxMessage(
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetInt32(2),
                    ParseJson(reader.GetString(3)),
                    reader.IsDBNull(4) ? null : ParseJson(reader.GetString(4)),
                    reader.GetFieldValue<DateTimeOffset>(5),
                    reader.GetInt32(6),
                    reader.GetGuid(7)));
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return messages;
    }

    /// <inheritdoc />
    public async Task MarkPublishedAsync(Guid messageId, Guid leaseId, CancellationToken cancellationToken = default)
    {
        await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlCommand command = new(
            "UPDATE klab_event_store_outbox SET published_at = now(), lease_id = NULL, locked_until = NULL, last_error = NULL WHERE message_id = @message_id AND lease_id = @lease_id AND published_at IS NULL",
            connection);
        command.Parameters.AddWithValue("message_id", messageId);
        command.Parameters.AddWithValue("lease_id", leaseId);
        int affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        if (affectedRows != 1)
        {
            throw new InvalidOperationException($"Outbox message '{messageId}' is no longer leased by this dispatcher.");
        }
    }

    /// <inheritdoc />
    public async Task ScheduleRetryAsync(Guid messageId, Guid leaseId, DateTimeOffset availableAt, string error, CancellationToken cancellationToken = default)
    {
        await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlCommand command = new(
            "UPDATE klab_event_store_outbox SET available_at = @available_at, lease_id = NULL, locked_until = NULL, last_error = @last_error WHERE message_id = @message_id AND lease_id = @lease_id AND published_at IS NULL",
            connection);
        command.Parameters.AddWithValue("available_at", availableAt);
        command.Parameters.AddWithValue("last_error", error);
        command.Parameters.AddWithValue("message_id", messageId);
        command.Parameters.AddWithValue("lease_id", leaseId);
        int affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        if (affectedRows != 1)
        {
            throw new InvalidOperationException($"Outbox message '{messageId}' is no longer leased by this dispatcher.");
        }
    }

    private static async Task InsertEventAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid streamId, long streamVersion, EventData @event, CancellationToken cancellationToken)
    {
        await using NpgsqlCommand command = new(
            """
            INSERT INTO klab_event_store_events
                (stream_id, stream_version, event_id, event_type, event_version, data, metadata, occurred_at)
            VALUES
                (@stream_id, @stream_version, @event_id, @event_type, @event_version, @data, @metadata, @occurred_at)
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("stream_id", streamId);
        command.Parameters.AddWithValue("stream_version", streamVersion);
        command.Parameters.AddWithValue("event_id", Guid.NewGuid());
        AddEventParameters(command, @event);
        command.Parameters.AddWithValue("occurred_at", DateTimeOffset.UtcNow);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task InsertOutboxMessageAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, EventData message, CancellationToken cancellationToken)
    {
        await using NpgsqlCommand command = new(
            """
            INSERT INTO klab_event_store_outbox
                (message_id, event_type, event_version, data, metadata, occurred_at, available_at)
            VALUES
                (@message_id, @event_type, @event_version, @data, @metadata, @occurred_at, @available_at)
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("message_id", Guid.NewGuid());
        AddEventParameters(command, message);
        command.Parameters.AddWithValue("occurred_at", DateTimeOffset.UtcNow);
        command.Parameters.AddWithValue("available_at", DateTimeOffset.UtcNow);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddEventParameters(NpgsqlCommand command, EventData @event)
    {
        command.Parameters.AddWithValue("event_type", @event.EventType);
        command.Parameters.AddWithValue("event_version", @event.EventVersion);
        command.Parameters.Add(new NpgsqlParameter("data", NpgsqlDbType.Jsonb)
        {
            Value = @event.Data.GetRawText()
        });
        command.Parameters.Add(new NpgsqlParameter("metadata", NpgsqlDbType.Jsonb)
        {
            Value = @event.Metadata?.GetRawText() is string metadata ? metadata : DBNull.Value
        });
    }

    private static void ValidateEvent(EventData @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentException.ThrowIfNullOrWhiteSpace(@event.EventType);
        ArgumentOutOfRangeException.ThrowIfLessThan(@event.EventVersion, 1);
    }

    private static JsonElement ParseJson(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}

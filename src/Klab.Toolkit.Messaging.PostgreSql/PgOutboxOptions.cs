using System;

namespace Klab.Toolkit.Messaging.PostgreSql;

/// <summary>
/// Configuration for the PostgreSQL outbox queue.
/// </summary>
public sealed class PgOutboxOptions
{
    /// <summary>
    /// Gets or sets the delay between polls when no events are available.
    /// </summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <summary>
    /// Gets or sets the processing lease duration.
    /// </summary>
    public TimeSpan LockDuration { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets or sets how often retained messages are cleaned up.
    /// </summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Gets or sets how long processed messages are retained.
    /// </summary>
    public TimeSpan ProcessedMessageRetention { get; set; } = TimeSpan.FromDays(7);

    /// <summary>
    /// Gets or sets how long failed messages are retained.
    /// </summary>
    public TimeSpan FailedMessageRetention { get; set; } = TimeSpan.FromDays(30);

    /// <summary>
    /// Gets or sets the consumer identifier used for inbox deduplication.
    /// </summary>
    public string ConsumerName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets how long inbox receipts are retained.
    /// </summary>
    public TimeSpan InboxRetention { get; set; } = TimeSpan.FromDays(90);
}

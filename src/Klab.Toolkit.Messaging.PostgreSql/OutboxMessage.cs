using System;

namespace Klab.Toolkit.Messaging.PostgreSql;

/// <summary>
/// Represents a persisted messaging event awaiting or completing processing.
/// </summary>
public sealed class OutboxMessage
{
    /// <summary>
    /// Gets or sets the event identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the assembly-qualified event type.
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the serialized event payload.
    /// </summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the event creation time in UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the processing status.
    /// </summary>
    public string Status { get; set; } = OutboxMessageStatus.Pending;

    /// <summary>
    /// Gets or sets the processing lease expiration time in UTC.
    /// </summary>
    public DateTime? LockedUntil { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the current processing claim.
    /// </summary>
    public Guid? LeaseId { get; set; }
}

internal static class OutboxMessageStatus
{
    public const string Pending = "Pending";
    public const string Processing = "Processing";
    public const string Processed = "Processed";
    public const string Failed = "Failed";
}

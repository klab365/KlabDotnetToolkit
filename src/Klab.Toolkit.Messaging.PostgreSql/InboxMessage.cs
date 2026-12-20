using System;

namespace Klab.Toolkit.Messaging.PostgreSql;

/// <summary>
/// Represents a successfully processed event for one consumer.
/// </summary>
public sealed class InboxMessage
{
    /// <summary>
    /// Gets or sets the consumer identifier.
    /// </summary>
    public string ConsumerName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the event idempotency key.
    /// </summary>
    public string IdempotencyKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the successful processing time in UTC.
    /// </summary>
    public DateTime ProcessedAt { get; set; }
}

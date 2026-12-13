using System;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Configures outbox batch processing and retry behavior.
/// </summary>
public sealed record OutboxDispatcherOptions
{
    /// <summary>
    /// Gets or initializes the maximum number of messages claimed per batch.
    /// </summary>
    public int BatchSize { get; init; } = 50;

    /// <summary>
    /// Gets or initializes the duration of a message lease.
    /// </summary>
    public TimeSpan LeaseDuration { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets or initializes the interval between polling batches.
    /// </summary>
    public TimeSpan PollingInterval { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Gets or initializes the initial retry delay.
    /// </summary>
    public TimeSpan InitialRetryDelay { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Gets or initializes the maximum retry delay.
    /// </summary>
    public TimeSpan MaximumRetryDelay { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Validates the configured values.
    /// </summary>
    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(BatchSize, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(LeaseDuration, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(PollingInterval, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(InitialRetryDelay, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(MaximumRetryDelay, InitialRetryDelay);
    }
}

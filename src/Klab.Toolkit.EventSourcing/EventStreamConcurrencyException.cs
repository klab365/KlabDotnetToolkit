using System;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Indicates that a stream changed since it was read.
/// </summary>
public sealed class EventStreamConcurrencyException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EventStreamConcurrencyException"/> class.
    /// </summary>
    public EventStreamConcurrencyException(Guid streamId, long expectedVersion, long actualVersion)
        : base($"Stream '{streamId}' was expected at version {expectedVersion}, but is at version {actualVersion}.")
    {
        StreamId = streamId;
        ExpectedVersion = expectedVersion;
        ActualVersion = actualVersion;
    }

    /// <summary>
    /// Gets the stream identifier.
    /// </summary>
    public Guid StreamId { get; }

    /// <summary>
    /// Gets the expected stream version.
    /// </summary>
    public long ExpectedVersion { get; }

    /// <summary>
    /// Gets the actual stream version.
    /// </summary>
    public long ActualVersion { get; }
}

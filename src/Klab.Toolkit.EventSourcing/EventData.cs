using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Represents a versioned event payload.
/// </summary>
public sealed record EventData(string EventType, int EventVersion, JsonElement Data, JsonElement? Metadata = null)
{
    /// <summary>
    /// Creates event data from a payload object.
    /// </summary>
    [RequiresDynamicCode("Serialization may require runtime code generation.")]
    [RequiresUnreferencedCode("Serialization may require types that cannot be statically analyzed.")]
    public static EventData Create<TEvent>(string eventType, TEvent data, int eventVersion = 1, object? metadata = null, JsonSerializerOptions? serializerOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        ArgumentOutOfRangeException.ThrowIfLessThan(eventVersion, 1);

        JsonElement serializedData = JsonSerializer.SerializeToElement(data, serializerOptions);
        JsonElement? serializedMetadata = metadata is null
            ? null
            : JsonSerializer.SerializeToElement(metadata, serializerOptions);

        return new EventData(eventType, eventVersion, serializedData, serializedMetadata);
    }
}

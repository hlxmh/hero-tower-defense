using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace HeroTD.Core.Content;

/// <summary>
/// Maps a content file's <c>kind</c> to the typed model it deserializes into.
/// New content kinds are added by registering them here; the loader does not change.
/// </summary>
public sealed class ContentKindRegistry
{
    private readonly Dictionary<string, Func<JsonElement, IContentDefinition?>> _deserializers =
        new(StringComparer.Ordinal);

    /// <summary>Creates a registry containing every built-in content kind.</summary>
    public static ContentKindRegistry CreateDefault()
    {
        var registry = new ContentKindRegistry();
        registry.Register(ProbeContent.KindName, ContentJsonContext.Default.ProbeContent);
        return registry;
    }

    public IEnumerable<string> Kinds => _deserializers.Keys;

    public void Register<T>(string kind, JsonTypeInfo<T> typeInfo)
        where T : class, IContentDefinition
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        ArgumentNullException.ThrowIfNull(typeInfo);

        if (!_deserializers.TryAdd(kind, element => element.Deserialize(typeInfo)))
        {
            throw new InvalidOperationException($"Content kind '{kind}' is already registered.");
        }
    }

    public bool IsRegistered(string kind) => _deserializers.ContainsKey(kind);

    /// <summary>Deserializes <paramref name="element"/> into the model registered for <paramref name="kind"/>.</summary>
    /// <exception cref="JsonException">The JSON does not match the model (unknown or missing properties, wrong types).</exception>
    internal IContentDefinition? Deserialize(string kind, JsonElement element) => _deserializers[kind](element);
}

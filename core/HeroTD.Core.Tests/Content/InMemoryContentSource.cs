using System.Diagnostics.CodeAnalysis;
using HeroTD.Core.Content;

namespace HeroTD.Core.Tests.Content;

/// <summary>Dictionary-backed content source that records every path requested.</summary>
internal sealed class InMemoryContentSource : IContentSource
{
    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);
    private readonly List<string> _requestedPaths = [];

    public IReadOnlyList<string> RequestedPaths => _requestedPaths;

    public InMemoryContentSource With(string path, string text)
    {
        _files[path] = text;
        return this;
    }

    public InMemoryContentSource WithManifest(params string[] files) =>
        With(ContentLoader.ManifestPath, ContentJson.Manifest(files));

    public bool TryReadText(string relativePath, [NotNullWhen(true)] out string? text)
    {
        _requestedPaths.Add(relativePath);
        return _files.TryGetValue(relativePath, out text);
    }
}

namespace HeroTD.Core.Content;

/// <summary>The content manifest: an ordered list of content files to load.</summary>
public sealed record ContentManifest
{
    public required int FormatVersion { get; init; }

    public required IReadOnlyList<string> Files { get; init; }
}

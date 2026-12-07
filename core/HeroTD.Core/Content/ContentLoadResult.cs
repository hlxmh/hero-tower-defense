namespace HeroTD.Core.Content;

/// <summary>The outcome of loading content: what loaded, plus every error encountered.</summary>
public sealed record ContentLoadResult(
    ContentManifest? Manifest,
    IReadOnlyList<LoadedContent> Files,
    IReadOnlyList<string> Errors)
{
    public bool Success => Errors.Count == 0;
}

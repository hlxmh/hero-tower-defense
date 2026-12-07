namespace HeroTD.Core.Content;

/// <summary>A successfully loaded content file.</summary>
public sealed record LoadedContent(string Path, string Kind, IContentDefinition Content);

using System.Diagnostics.CodeAnalysis;

namespace HeroTD.Core.Content;

/// <summary>
/// Abstract read-only access to content files, addressed by safe relative paths.
/// Implementations supply the actual storage (e.g. Godot <c>res://</c>, in-memory for tests).
/// </summary>
public interface IContentSource
{
    /// <summary>Reads the full text of a content file.</summary>
    /// <returns><c>true</c> with the text if the file exists; <c>false</c> if it does not.</returns>
    bool TryReadText(string relativePath, [NotNullWhen(true)] out string? text);
}

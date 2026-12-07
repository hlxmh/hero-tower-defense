using System;
using System.Diagnostics.CodeAnalysis;
using Godot;
using HeroTD.Core.Content;

namespace HeroTD.Game.Bootstrap;

/// <summary>Reads content files from <c>res://content/</c>, so it works both in the editor and inside an exported <c>.pck</c>.</summary>
public sealed class GodotContentSource : IContentSource
{
    private const string ContentRoot = "res://content/";

    public bool TryReadText(string relativePath, [NotNullWhen(true)] out string? text)
    {
        var path = ContentRoot + relativePath;
        if (!FileAccess.FileExists(path))
        {
            text = null;
            return false;
        }

        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read)
            ?? throw new InvalidOperationException($"Cannot open '{path}': {FileAccess.GetOpenError()}.");
        text = file.GetAsText();
        return true;
    }
}

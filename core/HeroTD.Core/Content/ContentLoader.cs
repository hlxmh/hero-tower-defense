using System.Text.Json;

namespace HeroTD.Core.Content;

/// <summary>
/// Loads the content manifest and every file it lists, validating as it goes.
/// All per-file errors are collected; a missing or unparseable manifest, or an unsupported
/// <c>formatVersion</c>, stops loading before any listed file is read.
/// </summary>
public static class ContentLoader
{
    public const string ManifestPath = "manifest.json";
    public const int SupportedFormatVersion = 1;
    public const string KindPropertyName = "kind";

    public static ContentLoadResult Load(IContentSource source) =>
        Load(source, ContentKindRegistry.CreateDefault());

    public static ContentLoadResult Load(IContentSource source, ContentKindRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(registry);

        var errors = new List<string>();
        var manifest = ReadManifest(source, errors);
        if (manifest is null)
        {
            return new ContentLoadResult(null, [], errors);
        }

        if (manifest.FormatVersion != SupportedFormatVersion)
        {
            errors.Add(
                $"{ManifestPath}: unsupported formatVersion {manifest.FormatVersion} " +
                $"(supported: {SupportedFormatVersion}).");
            return new ContentLoadResult(manifest, [], errors);
        }

        var files = new List<LoadedContent>();
        for (var index = 0; index < manifest.Files.Count; index++)
        {
            var path = manifest.Files[index];
            if (ContentPath.GetUnsafeReason(path) is { } unsafeReason)
            {
                // A blank path can't identify the entry, so point at its manifest index instead.
                var label = string.IsNullOrWhiteSpace(path) ? $"{ManifestPath} files[{index}]" : path;
                errors.Add($"{label}: unsafe content path: {unsafeReason}.");
                continue;
            }

            var loaded = LoadFile(source, registry, path, errors);
            if (loaded is not null)
            {
                files.Add(loaded);
            }
        }

        return new ContentLoadResult(manifest, files, errors);
    }

    private static ContentManifest? ReadManifest(IContentSource source, List<string> errors)
    {
        if (!source.TryReadText(ManifestPath, out var text))
        {
            errors.Add($"{ManifestPath}: file not found.");
            return null;
        }

        try
        {
            var manifest = JsonSerializer.Deserialize(text, ContentJsonContext.Default.ContentManifest);
            if (manifest is null)
            {
                errors.Add($"{ManifestPath}: manifest must be a JSON object.");
            }

            return manifest;
        }
        catch (JsonException ex)
        {
            errors.Add($"{ManifestPath}: invalid manifest: {ex.Message}");
            return null;
        }
    }

    private static LoadedContent? LoadFile(
        IContentSource source,
        ContentKindRegistry registry,
        string path,
        List<string> errors)
    {
        if (!source.TryReadText(path, out var text))
        {
            errors.Add($"{path}: file not found.");
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;

            var kind = ReadKind(root, registry, path, errors);
            if (kind is null)
            {
                return null;
            }

            var content = registry.Deserialize(kind, root);
            if (content is null)
            {
                errors.Add($"{path}: content deserialized to null.");
                return null;
            }

            return new LoadedContent(path, kind, content);
        }
        catch (JsonException ex)
        {
            errors.Add($"{path}: invalid content: {ex.Message}");
            return null;
        }
    }

    private static string? ReadKind(
        JsonElement root,
        ContentKindRegistry registry,
        string path,
        List<string> errors)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"{path}: content file must be a JSON object.");
            return null;
        }

        if (!root.TryGetProperty(KindPropertyName, out var kindElement) ||
            kindElement.ValueKind != JsonValueKind.String)
        {
            errors.Add($"{path}: missing required string property '{KindPropertyName}'.");
            return null;
        }

        var kind = kindElement.GetString()!;
        if (!registry.IsRegistered(kind))
        {
            errors.Add(
                $"{path}: unknown content kind '{kind}' " +
                $"(registered: {string.Join(", ", registry.Kinds)}).");
            return null;
        }

        return kind;
    }
}

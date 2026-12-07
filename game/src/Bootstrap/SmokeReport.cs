using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroTD.Core.Content;

namespace HeroTD.Game.Bootstrap;

/// <summary>Boot-time environment and content-load summary, formatted for the smoke test or the Boot label.</summary>
public sealed record SmokeReport(
    bool Passed,
    string GodotVersion,
    string DotNetVersion,
    string OperatingSystem,
    string Architecture,
    int? FormatVersion,
    int FilesLoaded,
    IReadOnlyList<string> Errors)
{
    private const string NoValue = "none";

    public static SmokeReport Capture(ContentLoadResult result) => new(
        result.Success,
        Engine.GetVersionInfo()["string"].AsString(),
        System.Environment.Version.ToString(),
        OS.GetName(),
        Engine.GetArchitectureName(),
        result.Manifest?.FormatVersion,
        result.Files.Count,
        result.Errors);

    /// <summary>One line starting with <see cref="SmokeTest.Marker"/>, for runners to parse.</summary>
    public string ToSingleLine()
    {
        // System.Text.Json messages contain " | LineNumber: ...", which would collide with the
        // " | " field separator, so '|' becomes '/'. errors stays last so runners can split safely.
        var errors = Errors.Count == 0
            ? NoValue
            : string.Join("; ", Errors.Select(error => error.ReplaceLineEndings(" ").Replace('|', '/')));
        var fields = Fields().Select(field => $"{field.Name}={field.Value}").Append($"errors={errors}");
        return SmokeTest.Marker + string.Join(" | ", fields);
    }

    /// <summary>Human-readable form, one field per line, errors listed individually.</summary>
    public string ToMultiLine()
    {
        var lines = Fields().Select(field => $"{field.Name}: {field.Value}").ToList();
        lines.Add($"errors: {(Errors.Count == 0 ? NoValue : Errors.Count.ToString())}");
        lines.AddRange(Errors.Select(error => $"  - {error}"));
        return string.Join('\n', lines);
    }

    private IEnumerable<(string Name, string Value)> Fields()
    {
        yield return ("result", Passed ? "PASS" : "FAIL");
        yield return ("godot", GodotVersion);
        yield return ("dotnet", DotNetVersion);
        yield return ("os", OperatingSystem);
        yield return ("arch", Architecture);
        yield return ("formatVersion", FormatVersion?.ToString() ?? NoValue);
        yield return ("files", FilesLoaded.ToString());
    }
}

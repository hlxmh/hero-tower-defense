using System.Text.Json;
using HeroTD.Core.Content;

namespace HeroTD.Core.Tests.Content;

/// <summary>Builders for the JSON documents used in content tests.</summary>
internal static class ContentJson
{
    public static string Manifest(params string[] files) =>
        Manifest(ContentLoader.SupportedFormatVersion, files);

    public static string Manifest(int formatVersion, params string[] files) =>
        $$"""{ "formatVersion": {{formatVersion}}, "files": {{JsonSerializer.Serialize(files)}} }""";

    public static string Probe(string message) =>
        $$"""{ "kind": "{{ProbeContent.KindName}}", "message": {{JsonSerializer.Serialize(message)}} }""";
}

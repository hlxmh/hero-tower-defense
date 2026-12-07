using System.Text.Json;
using System.Text.Json.Serialization;

namespace HeroTD.Core.Content;

/// <summary>Source-generated serialization metadata for all content models.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    ReadCommentHandling = JsonCommentHandling.Disallow,
    AllowTrailingCommas = false)]
[JsonSerializable(typeof(ContentManifest))]
[JsonSerializable(typeof(ProbeContent))]
internal sealed partial class ContentJsonContext : JsonSerializerContext
{
}

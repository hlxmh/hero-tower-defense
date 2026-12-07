using HeroTD.Core.Content;

namespace HeroTD.Core.Tests.Content;

public sealed class ContentLoaderTests
{
    private const string ProbePath = "probe/probe.json";
    private const string OtherProbePath = "probe/other.json";

    [Fact]
    public void Load_ValidContent_LoadsTypedFilesInManifestOrder()
    {
        var source = new InMemoryContentSource()
            .WithManifest(OtherProbePath, ProbePath)
            .With(ProbePath, ContentJson.Probe("hello"))
            .With(OtherProbePath, ContentJson.Probe("first"));

        var result = ContentLoader.Load(source);

        Assert.True(result.Success);
        Assert.Empty(result.Errors);
        Assert.NotNull(result.Manifest);
        Assert.Equal(ContentLoader.SupportedFormatVersion, result.Manifest.FormatVersion);
        Assert.Equal([OtherProbePath, ProbePath], result.Manifest.Files);
        Assert.Equal([OtherProbePath, ProbePath], result.Files.Select(f => f.Path));

        Assert.All(result.Files, f => Assert.Equal(ProbeContent.KindName, f.Kind));
        var first = Assert.IsType<ProbeContent>(result.Files[0].Content);
        var second = Assert.IsType<ProbeContent>(result.Files[1].Content);
        Assert.Equal(new ProbeContent { Kind = ProbeContent.KindName, Message = "first" }, first);
        Assert.Equal("hello", second.Message);
    }

    [Fact]
    public void Load_EmptyFileList_Succeeds()
    {
        var result = ContentLoader.Load(new InMemoryContentSource().WithManifest());

        Assert.True(result.Success);
        Assert.Empty(result.Files);
    }

    [Fact]
    public void Load_MissingManifest_FailsWithoutManifest()
    {
        var result = ContentLoader.Load(new InMemoryContentSource());

        AssertSingleError(result, ContentLoader.ManifestPath, "not found");
        Assert.Null(result.Manifest);
        Assert.Empty(result.Files);
    }

    [Theory]
    [InlineData("{ not json", "invalid manifest")]
    [InlineData("""{ "formatVersion": 1 }""", "invalid manifest")]
    [InlineData("""{ "formatVersion": 1, "files": [], "extra": true }""", "invalid manifest")]
    [InlineData("""[ "probe/probe.json" ]""", "invalid manifest")]
    [InlineData("null", "must be a JSON object")]
    public void Load_UnparseableManifest_StopsLoading(string manifestJson, string expectedFragment)
    {
        var source = new InMemoryContentSource()
            .With(ContentLoader.ManifestPath, manifestJson)
            .With(ProbePath, ContentJson.Probe("unused"));

        var result = ContentLoader.Load(source);

        AssertSingleError(result, ContentLoader.ManifestPath, expectedFragment);
        Assert.Null(result.Manifest);
        Assert.Equal([ContentLoader.ManifestPath], source.RequestedPaths);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Load_UnsupportedFormatVersion_ReportsErrorWithoutReadingFiles(int formatVersion)
    {
        var source = new InMemoryContentSource()
            .With(ContentLoader.ManifestPath, ContentJson.Manifest(formatVersion, ProbePath))
            .With(ProbePath, ContentJson.Probe("hello"));

        var result = ContentLoader.Load(source);

        AssertSingleError(result, ContentLoader.ManifestPath, $"unsupported formatVersion {formatVersion}");
        Assert.Empty(result.Files);
        Assert.Equal([ContentLoader.ManifestPath], source.RequestedPaths);
    }

    [Fact]
    public void Load_MissingFile_ReportsError()
    {
        var result = ContentLoader.Load(new InMemoryContentSource().WithManifest(ProbePath));

        AssertSingleError(result, ProbePath, "not found");
        Assert.Empty(result.Files);
    }

    [Theory]
    [InlineData("../probe.json", "'..'")]
    [InlineData("probe/../../probe.json", "'..'")]
    [InlineData("probe/..", "'..'")]
    [InlineData("/probe/probe.json", "absolute")]
    [InlineData("probe\\probe.json", "backslash")]
    [InlineData("C:/probe/probe.json", "':'")]
    [InlineData("res://probe/probe.json", "':'")]
    [InlineData("probe//probe.json", "empty segment")]
    [InlineData("probe/", "empty segment")]
    [InlineData("./probe.json", "'.'")]
    [InlineData("probe/./probe.json", "'.'")]
    [InlineData(" probe.json", "whitespace")]
    [InlineData("probe.json ", "whitespace")]
    [InlineData("\tprobe/probe.json", "whitespace")]
    public void Load_UnsafePath_ReportsErrorWithoutReading(string path, string expectedReason)
    {
        var source = new InMemoryContentSource()
            .WithManifest(path)
            .With(path, ContentJson.Probe("should not load"));

        var result = ContentLoader.Load(source);

        AssertSingleError(result, path, expectedReason);
        Assert.DoesNotContain(path, source.RequestedPaths);
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    [InlineData("null")]
    public void Load_BlankPath_ReportsManifestIndex(string blankEntryJson)
    {
        var source = new InMemoryContentSource()
            .With(
                ContentLoader.ManifestPath,
                $$"""{ "formatVersion": 1, "files": ["{{ProbePath}}", {{blankEntryJson}}] }""")
            .With(ProbePath, ContentJson.Probe("loads"));

        var result = ContentLoader.Load(source);

        AssertSingleError(result, $"{ContentLoader.ManifestPath} files[1]", "empty");
        Assert.Equal([ProbePath], result.Files.Select(file => file.Path));
    }

    [Theory]
    [InlineData("{ \"kind\": \"probe\", ")]
    [InlineData("{ \"kind\": \"probe\", \"message\": \"hi\", }")]
    [InlineData("")]
    public void Load_MalformedJson_ReportsError(string json)
    {
        var result = LoadSingleFile(json);

        AssertSingleError(result, ProbePath, "invalid content");
    }

    [Fact]
    public void Load_UnknownProperty_ReportsError()
    {
        var result = LoadSingleFile("""{ "kind": "probe", "message": "hi", "colour": "red" }""");

        AssertSingleError(result, ProbePath, "colour");
    }

    [Fact]
    public void Load_PropertyWithWrongCase_IsTreatedAsUnknown()
    {
        var result = LoadSingleFile("""{ "kind": "probe", "Message": "hi" }""");

        AssertSingleError(result, ProbePath, "Message");
    }

    [Theory]
    [InlineData("""{ "kind": "probe" }""")]
    [InlineData("""{ "kind": "probe", "message": null }""")]
    public void Load_MissingRequiredProperty_ReportsError(string json)
    {
        var result = LoadSingleFile(json);

        AssertSingleError(result, ProbePath, "message");
    }

    [Theory]
    [InlineData("""{ "message": "hi" }""")]
    [InlineData("""{ "kind": 7, "message": "hi" }""")]
    [InlineData("""{ "kind": null, "message": "hi" }""")]
    public void Load_MissingKind_ReportsError(string json)
    {
        var result = LoadSingleFile(json);

        AssertSingleError(result, ProbePath, $"'{ContentLoader.KindPropertyName}'");
    }

    [Fact]
    public void Load_NonObjectContent_ReportsError()
    {
        var result = LoadSingleFile("""[ "probe" ]""");

        AssertSingleError(result, ProbePath, "JSON object");
    }

    [Theory]
    [InlineData("monster")]
    [InlineData("Probe")]
    [InlineData("")]
    public void Load_UnregisteredKind_ReportsError(string kind)
    {
        var result = LoadSingleFile($$"""{ "kind": "{{kind}}", "message": "hi" }""");

        AssertSingleError(result, ProbePath, $"unknown content kind '{kind}'");
    }

    [Fact]
    public void Load_MultipleProblems_CollectsAllErrorsAndLoadsValidFiles()
    {
        const string missingPath = "probe/missing.json";
        const string malformedPath = "probe/malformed.json";
        const string unsafePath = "../escape.json";
        var source = new InMemoryContentSource()
            .WithManifest(missingPath, ProbePath, malformedPath, unsafePath)
            .With(ProbePath, ContentJson.Probe("still loads"))
            .With(malformedPath, "{");

        var result = ContentLoader.Load(source);

        Assert.False(result.Success);
        Assert.Equal(3, result.Errors.Count);
        Assert.StartsWith(missingPath, result.Errors[0]);
        Assert.StartsWith(malformedPath, result.Errors[1]);
        Assert.StartsWith(unsafePath, result.Errors[2]);
        var loaded = Assert.Single(result.Files);
        Assert.Equal(ProbePath, loaded.Path);
    }

    [Fact]
    public void Load_CustomRegistry_DispatchesToRegisteredKindsOnly()
    {
        var emptyRegistry = new ContentKindRegistry();

        var result = ContentLoader.Load(SingleFileSource(ContentJson.Probe("hi")), emptyRegistry);

        AssertSingleError(result, ProbePath, $"unknown content kind '{ProbeContent.KindName}'");
    }

    private static InMemoryContentSource SingleFileSource(string json) =>
        new InMemoryContentSource().WithManifest(ProbePath).With(ProbePath, json);

    private static ContentLoadResult LoadSingleFile(string json) =>
        ContentLoader.Load(SingleFileSource(json));

    private static void AssertSingleError(ContentLoadResult result, string path, string expectedFragment)
    {
        Assert.False(result.Success);
        var error = Assert.Single(result.Errors);
        Assert.StartsWith($"{path}: ", error);
        Assert.Contains(expectedFragment, error);
    }
}

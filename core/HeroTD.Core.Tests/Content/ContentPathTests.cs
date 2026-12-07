using HeroTD.Core.Content;

namespace HeroTD.Core.Tests.Content;

// Unsafe paths are covered through the loader in ContentLoaderTests.Load_UnsafePath_ReportsErrorWithoutReading.
public sealed class ContentPathTests
{
    [Theory]
    [InlineData("probe.json")]
    [InlineData("probe/probe.json")]
    [InlineData("a/b/c..d.json")]
    public void GetUnsafeReason_SafeRelativePath_ReturnsNull(string path) =>
        Assert.Null(ContentPath.GetUnsafeReason(path));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetUnsafeReason_BlankPath_ReportsEmpty(string? path) =>
        Assert.Equal("path is empty", ContentPath.GetUnsafeReason(path));
}

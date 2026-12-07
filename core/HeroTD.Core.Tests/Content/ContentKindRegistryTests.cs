using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using HeroTD.Core.Content;

namespace HeroTD.Core.Tests.Content;

public sealed class ContentKindRegistryTests
{
    [Fact]
    public void CreateDefault_RegistersProbe() =>
        Assert.True(ContentKindRegistry.CreateDefault().IsRegistered(ProbeContent.KindName));

    [Fact]
    public void Register_DuplicateKind_Throws()
    {
        var registry = ContentKindRegistry.CreateDefault();
        var typeInfo = (JsonTypeInfo<ProbeContent>)JsonSerializerOptions.Default.GetTypeInfo(typeof(ProbeContent));

        Assert.Throws<InvalidOperationException>(() => registry.Register(ProbeContent.KindName, typeInfo));
    }
}

using System.Text.Json;
using HeroTD.Core.Content;

namespace HeroTD.Core.Tests;

/// <summary>HeroTD.Core must stay engine-agnostic: no Godot assemblies or packages, direct or transitive.</summary>
public sealed class GodotIsolationTests
{
    private const string GodotPrefix = "Godot";

    [Fact]
    public void CoreAssembly_DoesNotReferenceGodot()
    {
        var references = typeof(ContentLoader).Assembly.GetReferencedAssemblies();

        Assert.NotEmpty(references);
        Assert.DoesNotContain(references, r => IsGodot(r.Name));
    }

    [Fact]
    public void TestDependencyGraph_ContainsNoGodotLibraries()
    {
        var depsFile = Assert.Single(Directory.GetFiles(AppContext.BaseDirectory, "*.deps.json"));
        using var deps = JsonDocument.Parse(File.ReadAllText(depsFile));

        // Library keys are "Name/Version", e.g. "xunit.v3/4.0.4".
        var libraryNames = deps.RootElement
            .GetProperty("libraries")
            .EnumerateObject()
            .Select(library => library.Name.Split('/')[0])
            .ToList();

        Assert.Contains(typeof(ContentLoader).Assembly.GetName().Name, libraryNames);
        Assert.DoesNotContain(libraryNames, IsGodot);
    }

    private static bool IsGodot(string? name) =>
        name is not null && name.StartsWith(GodotPrefix, StringComparison.OrdinalIgnoreCase);
}

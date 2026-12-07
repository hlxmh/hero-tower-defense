namespace HeroTD.Core.Content;

/// <summary>M0 smoke-test content kind used to prove the loading pipeline end to end.</summary>
public sealed record ProbeContent : IContentDefinition
{
    public const string KindName = "probe";

    public required string Kind { get; init; }

    public required string Message { get; init; }
}

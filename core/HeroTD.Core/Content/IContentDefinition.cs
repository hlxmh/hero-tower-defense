namespace HeroTD.Core.Content;

/// <summary>A typed content model. Every content file carries its <c>kind</c> discriminator.</summary>
public interface IContentDefinition
{
    string Kind { get; }
}

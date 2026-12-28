namespace Foundry.Domain.ClientGeneration;

/// <summary>How far the client generator says it has brought a language: Kiota's own words, never Foundry's judgement of the code.</summary>
public enum ClientMaturity
{
    Experimental,
    Preview,
    Stable,
}

namespace Foundry.Domain.Catalogue;

/// <summary>What the mock answers to the very call of one of its examples.</summary>
public enum GraphQlAnswered
{
    /// <summary>This example.</summary>
    Itself,

    /// <summary>Another example, which it finds first.</summary>
    Another,

    /// <summary>No example: it does not recognise the call.</summary>
    Nothing,

    /// <summary>A rule written in Microcks decides it, or a call of several operations at once: Foundry does not know.</summary>
    Untold,
}

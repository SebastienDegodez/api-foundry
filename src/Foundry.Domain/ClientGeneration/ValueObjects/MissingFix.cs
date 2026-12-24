namespace Foundry.Domain.ClientGeneration;

/// <summary>Why a touched call has no fix (FR-505, Q2); <see cref="None"/> for one that has.</summary>
public enum MissingFix
{
    None,

    /// <summary>One of its changes has no migration guide published.</summary>
    NoPublishedGuide,

    /// <summary>The change its guide describes cannot be made to its lines, or would not compile against the version aimed at.</summary>
    GuideNotApplicable,

    /// <summary>As <see cref="GuideNotApplicable"/>: nothing in scope at the call has the name of the field its guide adds.</summary>
    NoValueOfItsName,

    /// <summary>Its file is not one Foundry changes: generated, reached by a link, of another repository, or of an unknown encoding.</summary>
    FileNotChangeable,

    /// <summary>The compiler of the person's machine could not look for it.</summary>
    NotLookedFor,
}

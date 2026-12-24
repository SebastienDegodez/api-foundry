namespace Foundry.Domain.Access;

/// <summary>What a person may do with an API (A2.2), from the weakest to the strongest: a stronger right holds every weaker one.</summary>
public enum ApiRight
{
    /// <summary>« API: Read ».</summary>
    Read = 1,

    /// <summary>« API: Modify »: generates, reviews, opens pull requests.</summary>
    Modify = 2,

    /// <summary>« API: Manage »: chooses who may read it, announces the end of a version.</summary>
    Manage = 3,
}

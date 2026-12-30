namespace Foundry.Domain.Catalogue;

/// <summary>How the mock of an operation of a GraphQL API chooses, among its examples, the one it answers a call with.</summary>
public enum GraphQlDispatch
{
    /// <summary>By the values of the arguments of the call: no example answers any other value.</summary>
    Arguments,

    /// <summary>It does not tell the calls apart: the first example answers each of them.</summary>
    First,

    /// <summary>By a rule its team wrote in Microcks, which Foundry does not read.</summary>
    Rule,
}

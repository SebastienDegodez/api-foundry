namespace Foundry.Application.Catalogue;

/// <summary>
/// Lines of a contract written as one block (the fields of a type or of a message, the values of an enumeration), and the ways to shorten it, in their
/// order: without what the contract says of them, then with the start alone of their long lists, then without the last of them. Each says what it left out.
/// </summary>
internal interface ICutLines
{
    /// <summary>How many of them there are.</summary>
    int Count { get; }

    /// <summary>The types whose values these lines give, which no other needs to give again.</summary>
    IEnumerable<string> Describes { get; }

    /// <summary>What was shortened or left out, said under the block.</summary>
    IReadOnlyList<Phrase> Notes { get; }

    ICutLines WithoutDescriptions();

    ICutLines WithShortLists();

    ICutLines First(int count);

    /// <summary>The block, the values of the types <paramref name="described"/> elsewhere not given again.</summary>
    IReadOnlyList<Phrase> Written(IReadOnlySet<string> described);
}

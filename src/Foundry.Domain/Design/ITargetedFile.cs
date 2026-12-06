namespace Foundry.Domain.Design;

/// <summary>
/// A team file whose values answer the fields it targets (a dictionary, rank 3; a promoted memory file, rank 4): its
/// entries, the rule by which it targets a field and the origin its values take.
/// </summary>
internal interface ITargetedFile
{
    DictionaryEntries Entries { get; }

    /// <summary>The origin of its values: <c>dictionary &lt;file&gt;</c>, <c>memory &lt;file&gt;</c>.</summary>
    ValueOrigin Origin { get; }

    bool Targets(ValueField valueField);
}

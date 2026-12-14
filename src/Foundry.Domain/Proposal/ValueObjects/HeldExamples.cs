using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The examples the APIExamples files of one API name, in the order of the files, then of each file. Microcks reads every
/// file of an API, so an example one of them names is held, whichever file it is in (E1.6, #624).
/// </summary>
public sealed record HeldExamples(ValueList<HeldExample> Examples)
{
    /// <summary>No file, no example.</summary>
    public static HeldExamples None { get; } = new([]);

    /// <summary>
    /// The examples the files of this API name: a file whose metadata names another API, or another version, is not one of
    /// its files.
    /// </summary>
    public static HeldExamples Of(ApiIdentity api, IEnumerable<NamedExamplesFile> files) =>
        new(files.Where(file => file.Api == api).SelectMany(file => file.Examples).ToValueList());

    /// <summary>The names of the examples held for this operation, once each.</summary>
    public ValueList<string> NamesOf(OperationKey operation) =>
        Examples.Where(held => held.Example.Operation == operation).Select(held => held.Example.Name).Distinct().ToValueList();

    /// <summary>
    /// What adding these proposed examples to the files decides: each one no file names yet is added, each other one is
    /// left out with the first file that names it; nothing held is ever replaced.
    /// </summary>
    public ExamplesMerge Merge(HeldExamples proposed)
    {
        var examples = proposed.Examples.Select(held => held.Example).ToList();
        return new ExamplesMerge(
            examples.Where(example => Holder(example) is null).ToValueList(),
            examples.Select(Holder).OfType<HeldExample>().ToValueList());
    }

    private HeldExample? Holder(NamedExample example) => Examples.FirstOrDefault(held => held.Example == example);
}

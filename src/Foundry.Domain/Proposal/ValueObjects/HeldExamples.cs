using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The examples the APIExamples files of one API name, in the order of the files, then of each file. Microcks reads every
/// file of an API, so an example one of them names is held, whichever file it is in (E1.6, #624).
/// </summary>
public sealed record HeldExamples(ValueList<HeldExample> Examples)
{
    /// <summary>
    /// The examples the files of this API name: a file whose metadata names another API, or another version, is not one of
    /// its files.
    /// </summary>
    public static HeldExamples Of(ApiIdentity api, IEnumerable<NamedExamplesFile> files) =>
        new(files.Where(file => file.Api == api).SelectMany(file => file.Examples).ToValueList());

    /// <summary>The names of the examples held for this operation, once each: under its name in the files, which a query and a mutation of GraphQL share.</summary>
    public ValueList<string> NamesOf(OperationKey operation) =>
        Examples.Where(held => held.Example.Operation.InExamplesFile() == operation.InExamplesFile()).Select(held => held.Example.Name).Distinct().ToValueList();

    /// <summary>
    /// What adding these proposed examples to the files decides: each one no file names yet is added, each other one is
    /// left out with the first file that names it; nothing held is ever replaced.
    /// </summary>
    public ExamplesMerge Merge(HeldExamples proposed)
    {
        var examples = proposed.Examples.Select(held => held.Example).ToList();
        return new ExamplesMerge(
            examples.Where(example => Holder(example) is null).ToValueList(),
            examples.Select(example => Holder(example) is { } holder ? holder with { Example = example } : null).OfType<HeldExample>().ToValueList());
    }

    private HeldExample? Holder(NamedExample example) => Examples.FirstOrDefault(held => held.Example.TakesThePlaceOf(example));
}

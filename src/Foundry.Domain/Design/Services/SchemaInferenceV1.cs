using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// <c>schema.inference v1</c> (PRD §8): the schema of the bodies observed at one place, the request bodies of an operation or
/// its response bodies of one status. A property present in every object observed at its place is required, optional
/// otherwise, with its counts; the elements of every array are one place, <c>items</c>; a place observed with two types or
/// more, <c>null</c> aside, is a conflict, flagged with each type and its count and never decided; a masked value proves a
/// presence, never a type. At most <see cref="Bodies"/> bodies per place are read, within the budget of the consolidation;
/// an unreadable body is not read.
/// </summary>
public static class SchemaInferenceV1
{
    public static readonly AlgorithmReference Reference = new("schema.inference", 1);

    internal const int Bodies = 200;

    internal static SchemaTally Inferred(IReadOnlyList<ObservedBody> bodies, InferenceBudget budget)
    {
        var root = new SchemaTally();
        budget.Omit(Omission.Body, Math.Max(0, bodies.Count - Bodies));
        foreach (var body in bodies.Take(Bodies).Where(body => budget.Read(body.Content)))
        {
            Add(root, body, budget);
        }

        return root;
    }

    private static void Add(SchemaTally root, ObservedBody body, InferenceBudget budget)
    {
        var value = body.Inferred();
        if (value is null)
        {
            budget.Omit(Omission.Unreadable, 1);
            return;
        }

        root.Add(value, budget);
    }
}

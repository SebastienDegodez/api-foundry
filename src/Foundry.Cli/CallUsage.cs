using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Cli;

/// <summary>
/// How a call of an operation is typed (P5.3): <c>foundry call acme-payments refunds.create {paymentId} --amount {amount} [--reason {reason}]</c>,
/// each value to fill between braces, as the contract writes the parameters of a path, and what a call does without between brackets.
/// </summary>
internal sealed class CallUsage(CommandModel model)
{
    /// <summary>The command; none for an operation no call takes.</summary>
    public string? Of(string api, string operation, DescribedOperationViewModel described)
    {
        if (!described.Callable)
        {
            return null;
        }
        var fields = described.Arguments.Where(argument => argument.Spot.Place != CallPlace.Path).DistinctBy(argument => argument.Spot.Name).ToList();
        string[] separator = fields.Any(field => model.Call.Option("--" + field.Spot.Name) is not null) ? ["--"] : [];
        return string.Join(' ', (string[])
        [
            "foundry", "call", ShellWord.Of(api), ShellWord.Of(operation),
            .. described.Arguments.Where(argument => argument.Spot.Place == CallPlace.Path).Select(argument => Filled(argument.Spot.Name)),
            .. separator,
            .. fields.Select(field => Named(field, described.Arguments)),
        ]);
    }

    /// <summary>How a call types a field: a value of the path by its place, any other by its name.</summary>
    public static string ArgumentOf(CatalogueField field) =>
        field.Place.Equals(nameof(CallPlace.Path), StringComparison.OrdinalIgnoreCase) ? Filled(field.Name) : "--" + field.Name;

    /// <summary>A named field; two of the same name are typed once, as soon as one is required.</summary>
    private static string Named(OperationArgument field, IReadOnlyList<OperationArgument> arguments)
    {
        var typed = "--" + field.Spot.Name + " " + Filled(field.Spot.Name);
        return arguments.Any(argument => argument.Required && argument.Spot.Place != CallPlace.Path && argument.Spot.Name == field.Spot.Name) ? typed : "[" + typed + "]";
    }

    private static string Filled(string name) => "{" + name + "}";
}

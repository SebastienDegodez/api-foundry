using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The path of the request of a call, its values in place (<c>/payments/42/refunds</c>), and the parameters the contract
/// types in it, none when nothing says them.
/// </summary>
public sealed record CallPath(string Text, ValueList<PathParameter> Parameters)
{
    /// <summary>
    /// The value of the parameter of this name as the indexer of the .NET client of Kiota takes it (<c>42</c>,
    /// <c>Guid.Parse("…")</c>); a text when the contract does not type it, or when no value of its
    /// type is safe to write from this one (<see cref="KiotaIndexers"/>).
    /// </summary>
    internal string Index(string parameter, string value) =>
        Parameters.FirstOrDefault(typed => typed.Name == parameter)?.Written(value) ?? CallText.Quoted(value);
}

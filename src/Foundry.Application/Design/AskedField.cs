using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// One gap as the AI is asked about it: its operation (<c>POST /pastry</c>), its path (<c>request.body.price</c>), its
/// field name and its schema as JSON text (type, format, pattern, bounds, lengths, <c>multipleOf</c>).
/// </summary>
public sealed record AskedField(string Operation, string Path, string Name, string Schema)
{
    /// <summary>The gap as the AI is asked about it: where it is and its schema, never a value.</summary>
    public static AskedField Of(ValueField gap) => new(gap.Operation.Value, gap.Path.Text, gap.Name, gap.Schema.Description());
}

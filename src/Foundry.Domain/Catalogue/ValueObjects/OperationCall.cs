using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The call of an operation made from what a person typed (FR-501, FR-502): its request and its headers, sent to the mock of the API, or to its recette (FR-502), and nowhere else.</summary>
public sealed record OperationCall(CallRequest Request, ValueList<CallMember> Headers)
{
    /// <summary>The call on this mock; refused with <see cref="CallArgumentRefusedException"/> when a value would lead out of it.</summary>
    public MockCall On(MockAddress mock) =>
        MockCall.Of(mock, Request.Address.Path.Text, Request.Address.QueryText())
            ?? throw OutOfTarget();

    /// <summary>The call on this recette; refused with <see cref="CallArgumentRefusedException"/> when a value would lead out of it.</summary>
    public RecetteCall On(RecetteAddress recette) =>
        RecetteCall.Of(recette, Request.Address.Path.Text, Request.Address.QueryText())
            ?? throw OutOfTarget();

    /// <summary>The headers as text; refused when one holds what a header cannot carry (a line break, a letter out of ASCII).</summary>
    public IReadOnlyDictionary<string, string> HeaderTexts() =>
        Headers.DistinctBy(header => header.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(header => header.Name, Sendable, StringComparer.OrdinalIgnoreCase);

    private CallArgumentRefusedException OutOfTarget() => new(CallArgumentFlaw.NotSendable, Request.Address.Path.Text);

    private static string Sendable(CallMember header)
    {
        var text = string.Join(',', CallAddress.TextOf(header.Value));
        return text.All(character => character is >= ' ' and <= '~')
            ? text
            : throw new CallArgumentRefusedException(CallArgumentFlaw.NotSendable, "--" + header.Name);
    }
}

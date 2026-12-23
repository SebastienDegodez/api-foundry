using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The call of an operation made from what a person typed (FR-501, FR-502): its request and its headers, sent to the mock of the API and nowhere else.</summary>
public sealed record OperationCall(CallRequest Request, ValueList<CallMember> Headers)
{
    /// <summary>The call on this mock; refused with <see cref="CallArgumentRefusedException"/> when a value would lead out of it.</summary>
    public MockCall On(MockAddress mock) =>
        MockCall.Of(mock, Request.Address.Path.Text, Request.Address.QueryText())
            ?? throw new CallArgumentRefusedException(CallArgumentFlaw.NotSendable, Request.Address.Path.Text);

    /// <summary>The headers as text; refused when one holds what a header cannot carry (a line break, a letter out of ASCII).</summary>
    public IReadOnlyDictionary<string, string> HeaderTexts() =>
        Headers.DistinctBy(header => header.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(header => header.Name, Sendable, StringComparer.OrdinalIgnoreCase);

    private static string Sendable(CallMember header)
    {
        var text = string.Join(',', CallAddress.TextOf(header.Value));
        return text.All(character => character is >= ' ' and <= '~')
            ? text
            : throw new CallArgumentRefusedException(CallArgumentFlaw.NotSendable, "--" + header.Name);
    }
}

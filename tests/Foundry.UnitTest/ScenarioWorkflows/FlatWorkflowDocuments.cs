using System.Globalization;
using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// Writes a generated document as one line per scalar, its keys joined by <c> &gt; </c> and the index of a sequence element
/// in brackets: <c>workflows[0] &gt; steps[2] &gt; stepId: getOrder</c>. What the scenarios read the document's structure
/// from; the YAML writer is proven by the infrastructure tests and the walking skeleton.
/// </summary>
internal sealed class FlatWorkflowDocuments : IGeneratedDocumentWriterGateway
{

    public ValueTask<string> WriteAsync(DocumentMapping document, CancellationToken cancellationToken) => ValueTask.FromResult(Write(document));
    internal const string Separator = " > ";

    private static string Write(DocumentMapping document)
    {
        List<string> lines = [];
        Flatten(string.Empty, document, lines);
        return string.Join("\n", lines) + "\n";
    }

    private static void Flatten(string at, IDocumentNode node, List<string> lines)
    {
        switch (node)
        {
            case DocumentMapping mapping:
                foreach (var (key, value) in mapping.Entries)
                {
                    Flatten(at.Length == 0 ? key : at + Separator + key, value, lines);
                }

                break;
            case DocumentSequence sequence:
                for (var index = 0; index < sequence.Elements.Count; index++)
                {
                    Flatten(at + "[" + index.ToString(CultureInfo.InvariantCulture) + "]", sequence.Elements[index], lines);
                }

                break;
            case DocumentText text:
                lines.Add(at + ": " + text.Value);
                break;
            case DocumentNumber number:
                lines.Add(at + ": " + number.Value.ToString(CultureInfo.InvariantCulture));
                break;
            case DocumentFlag flag:
                lines.Add(at + ": " + (flag.Value ? "true" : "false"));
                break;
            default:
                throw new InvalidOperationException("Unknown document node: " + node);
        }
    }
}

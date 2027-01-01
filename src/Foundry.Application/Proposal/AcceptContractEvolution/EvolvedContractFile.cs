using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>The file of a contract where its team writes it: its place, and its text, which the changes are looked for in.</summary>
public sealed record EvolvedContractFile(FilePlace Place, WrittenContractText Text);

/// <summary>A file on a branch of a repository.</summary>
public sealed record FilePlace(RepositoryBranch Branch, DocumentPath Path);

/// <summary>A text as its file has it, and its words, with the same line ends whatever the file has.</summary>
public sealed record WrittenContractText(string Written, ContractWords Words)
{
    private const string WindowsLineEnd = "\r\n";

    /// <summary>The text once changed, with the line ends of the file; none when a change no longer stands in it once, and only once.</summary>
    public string? Once(ValueList<ContractEdit> edits)
    {
        try
        {
            var revised = Words.RevisedBy(edits).Revised();
            return Written.Contains(WindowsLineEnd, StringComparison.Ordinal) ? revised.Replace("\n", WindowsLineEnd, StringComparison.Ordinal) : revised;
        }
        catch (Exception moved) when (moved is EvolutionPassageNotFoundException or EvolutionPassageAmbiguousException or EvolutionEditsOverlapException)
        {
            return null;
        }
    }
}

using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The identifier of a proposed evolution of a contract: the print of who proposes it and of what it asks, so that an agent that sends the
/// same proposal again, unsure the first one arrived, names the one already in review.
/// </summary>
public sealed record EvolutionId(string Value)
{
    public static EvolutionId Of(EvolutionAuthor author, ApiName api, EvolutionRequest request)
    {
        string[] said = [author.Space.Value, author.Agent.Person, author.Agent.Client, api.Value, request.Reason, .. request.Edits.SelectMany(edit => new[] { edit.Before, edit.After })];
        // Each text with its length: no two proposals read the same.
        var whole = string.Concat(said.Select(text => $"{text.Length}:{text}"));
        return new(Convert.ToHexStringLower(SHA256.HashData(Encoding.Unicode.GetBytes(whole))));
    }
}

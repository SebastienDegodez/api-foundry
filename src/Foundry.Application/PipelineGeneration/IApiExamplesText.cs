using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.PipelineGeneration;

/// <summary>Port: reads APIExamples texts, and adds examples to one of them as text, so that none of its lines changes.</summary>
public interface IApiExamplesText
{
    /// <summary>The APIExamples file of this text, its examples held at this path; none for a text that is not one.</summary>
    NamedExamplesFile? Read(string path, string content);

    /// <summary>
    /// The text of the API's examples file once the added examples of the proposal are in it, each copied as the proposal
    /// writes it, under its operation or in a new operation; with no file yet, the proposal with only the added examples.
    /// </summary>
    string Merged(string? target, string proposal, ValueList<NamedExample> added);
}

using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: what a correction reads besides the proposal and the repository: the time of the decision (E1.13) and the example
/// editing (E5.5). Synchronous and read-only; its adapter forwards them and decides nothing.
/// </summary>
public interface ICorrectionSources
{
    DateTimeOffset Now();

    ExampleEditing Editing();
}

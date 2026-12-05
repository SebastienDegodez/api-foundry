using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>
/// Port: writes the APIExamples of an API. It takes no language: artefacts are never translated, so whoever generates
/// them, in whatever language, gets the same files.
/// </summary>
public interface IExamplesWriter
{
    string Write(ApiIdentity api, IReadOnlyList<OperationKey> operations, Seed seed);
}

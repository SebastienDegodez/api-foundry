using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// The generation of a typed client, planned: the API and the text of its contract as the catalogue served it, the language
/// as Kiota names it, the class, namespace and folder of the client, and the version of Kiota that writes it.
/// </summary>
public sealed record ApiClientPlanViewModel(
    ApiIdentity Api,
    string Contract,
    string Language,
    string ClassName,
    string Namespace,
    string Folder,
    string GeneratorVersion);

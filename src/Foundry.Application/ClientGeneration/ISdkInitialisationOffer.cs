using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: to whom and in which languages the initialisation of an SDK repository is offered (EP-007): the owner team of the
/// API, in a language the instance offers. A repository already initialised needs neither to be regenerated.
/// </summary>
public interface ISdkInitialisationOffer : ISdkApiOwners
{
    OfferedLanguages Offered();
}

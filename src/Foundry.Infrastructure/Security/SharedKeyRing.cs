using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The key ring that protects the browser session (its cookie and the sign-in it starts), kept in the storage every replica
/// shares (<see cref="IBrowserSessionKeyStore"/>): the cookie one replica gives opens every other one, and a restart signs
/// no one out. The keys are kept as ASP.NET Core writes them; whoever reads that storage can read them, as they can read
/// the rest of the instance's state.
/// </summary>
internal sealed class SharedKeyRing(IBrowserSessionKeyStore store) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements() => [.. store.All().Select(xml => XElement.Parse(xml))];

    public void StoreElement(XElement element, string friendlyName) =>
        store.Keep(friendlyName, element.ToString(SaveOptions.DisableFormatting));
}

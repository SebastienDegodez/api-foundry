using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: a contract text whose servers are replaced by the address of the mock of its API, as the catalogue serves it to a
/// typed client's generator (EP-004-S02 Q2): Kiota takes the first entry of <c>servers</c> as the default address of the
/// client, so the client aims at the mock until the person changes it, never at production (principle 2).
/// </summary>
public interface IMockServedContracts
{
    /// <summary>
    /// The text with one server, the mock, at its root and none on its paths and operations; refused with
    /// <see cref="CatalogueContractUnavailableException"/> when the text cannot be read.
    /// </summary>
    string PointedAt(string content, MockAddress mock);
}

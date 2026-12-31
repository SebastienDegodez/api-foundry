using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Catalogue;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>The APIs with a contract of a catalogue, as the gift of an SDK repository asks for them, read by the adapter the host wires.</summary>
internal static class CataloguedApis
{
    internal static IApiProvenances Named(params string[] names) => new CatalogueApiProvenances(new KeptCatalogue(InternalCatalogue.Of(
        [.. names.Select(name => new CatalogueEntry(new ServedApi(ApiIdentity.Of(name, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(PassClock.Now))))],
        PassClock.Now)));
}

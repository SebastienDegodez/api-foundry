using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The mocks of the partners as Microcks serves them (FR-604), with reads only: Foundry never writes to Microcks, the CI of the
/// sandbox repository does. A mock is a service that carries their label, known by its name; the print of its contract is that
/// of the text Microcks keeps, and its examples are the named pairs it answers with.
/// </summary>
internal sealed class MicrocksPartnerMocks(MicrocksReads? reads)
{
    /// <summary>The label of the mocks of the partners: they are no API of the internal catalogue.</summary>
    internal const string LabelKey = "foundry";

    internal const string Label = "partner-mock";

    private const int PageSize = 100;

    /// <summary>Whether this service is the mock of a partner, which the CI of the sandbox repository imported.</summary>
    internal static bool IsOne(JsonTree service) => service.Path("metadata").Path("labels").Path(LabelKey).AsText(string.Empty) == Label;

    /// <summary>What is served under each of these names, every version of it; none when Microcks cannot be read.</summary>
    internal async Task<IReadOnlyList<ServedPartnerMock>?> ServedAsync(IReadOnlyCollection<PartnerMockName> mocks, CancellationToken cancellationToken)
    {
        if (reads is null)
        {
            return null;
        }

        try
        {
            List<ServedPartnerMock> served = [];
            var (page, count) = (0, 0);
            do
            {
                var listed = (await reads.GetAsync($"/api/services?page={page}&size={PageSize}", cancellationToken).ConfigureAwait(false)).Elements().ToList();
                count = listed.Count;
                foreach (var service in listed.Where(IsOne))
                {
                    if (mocks.FirstOrDefault(mock => mock.Value == service.Path("name").AsText()) is { } name)
                    {
                        served.Add(await ServedAsync(reads, name, service, cancellationToken).ConfigureAwait(false));
                    }
                }

                page++;
            }
            while (count == PageSize);

            return served;
        }
        catch (MicrocksUnavailableException)
        {
            return null;
        }
    }

    private static async Task<ServedPartnerMock> ServedAsync(MicrocksReads reads, PartnerMockName name, JsonTree service, CancellationToken cancellationToken)
    {
        var api = ApiIdentity.Of(service.Path("name").AsText(), service.Path("version").AsText());
        var resources = await reads.GetAsync("/api/resources/service/" + Uri.EscapeDataString(service.Path("id").AsText()), cancellationToken).ConfigureAwait(false);
        var contract = resources.Elements().Where(resource => resource.Path("type").AsText() == "OPEN_API_SPEC").Select(resource => resource.Path("content").AsText()).FirstOrDefault(string.Empty);
        var examples = await MicrocksServiceMessages.OfAsync(reads, api, cancellationToken).ConfigureAwait(false);
        return new ServedPartnerMock(name, api.Version, PartnerMockPrint.Of(contract), examples.Count, MicrocksRestContracts.Instant(service.Path("metadata").Path("lastUpdate")));
    }
}

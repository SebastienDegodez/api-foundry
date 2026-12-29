using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.ClientGeneration;
using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The contract an SDK is generated from (EP-007), for the CI of its repository, by the token its forge signs, and for the owner
/// team: which one is the last Foundry imported, or which version the one of a repository and a commit is
/// (<c>GET /api/portal/apis/{name}/sdk-repositories/{language}/contract</c>), and its text, the bytes git holds
/// (<c>GET …/contract/{commit}?repository=…</c>). Translates the request into the domain's values; the use cases decide who
/// reads what, and that only what Foundry imported is read. A run refused reads one answer, whatever is wrong with it: the log tells what its token
/// named and what was expected.
/// </summary>
internal static partial class SdkContractEndpoints
{
    public static RouteGroupBuilder MapSdkContracts(this RouteGroupBuilder api)
    {
        const string Contract = "/portal/apis/{name}/sdk-repositories/{language}/contract";
        api.MapGet(Contract, async (string name, string language, string? repository, string? commit, Paging paging, HttpContext context, ReadSdkContractUseCase read, ILoggerFactory logs) =>
            paging.Of(await ToldAsync(logs, () => read.HandleAsync(new ReadSdkContractQuery(TargetOf(name, language), SdkPipelines.RunOf(context.User), repository is null && commit is null ? null : ReferenceOf(repository, commit)), context.RequestAborted)),
                answer => answer.Guides, (answer, rows) => answer with { Guides = rows }));
        api.MapGet(Contract + "/{commit}", async (string name, string language, string commit, string? repository, HttpContext context, ReadSdkContractFileUseCase read, ILoggerFactory logs) =>
            Results.Bytes((await ToldAsync(logs, () => read.HandleAsync(new ReadSdkContractFileQuery(TargetOf(name, language), SdkPipelines.RunOf(context.User), ReferenceOf(repository, commit)), context.RequestAborted))).Content, "application/yaml"));
        return api;
    }

    /// <summary>What <paramref name="read"/> reads; a run it refuses is told in the log.</summary>
    private static async Task<T> ToldAsync<T>(ILoggerFactory logs, Func<Task<T>> read)
    {
        try
        {
            return await read();
        }
        catch (SdkContractReservedException reserved) when (reserved.Refused is { } refused)
        {
            LogRefused(logs.CreateLogger(typeof(SdkContractEndpoints)), reserved.Api.Value,
                Told(refused.Run.RepositoryId, refused.Run.Trigger.Reference, refused.Run.Trigger.Start), ExpectedOf(refused));
            throw;
        }
    }

    private static string ExpectedOf(SdkRunRefused refused) => refused.Expected switch
    {
        null => "none: no SDK repository is given for it, its pipeline is revoked, no team owns the API, it is deleted from the catalogue, or Foundry cannot read the repository",
        var expected when expected.Admits(refused.Run) => "another repository, the one of its first contract: this one has the same name",
        var expected => Told(expected.Id, "refs/heads/" + expected.Branch.Name, new RunStart(null, expected.Branch.Pipeline)),
    };

    /// <summary>A run on one line, whatever its token holds.</summary>
    private static string Told(string repository, string reference, RunStart start) => Printable.Of(
        $"repository {repository} on {reference}" + (start.Event is null ? string.Empty : $", event {start.Event}") + (start.Pipeline is null ? string.Empty : $", pipeline {start.Pipeline}"));

    [LoggerMessage(Level = LogLevel.Warning, Message = "A pipeline was refused the contract of {Api}. Its token: {Named}. Expected: {Expected}.")]
    private static partial void LogRefused(ILogger logger, string api, string named, string expected);

    private static SdkTarget TargetOf(string name, string language) => new(new ApiName(name), ClientLanguage.OfSdk(language));

    private static ContractReference ReferenceOf(string? repository, string? commit) =>
        new(RepositoryName.Written(repository ?? string.Empty), new ContractCommit(commit ?? string.Empty));
}

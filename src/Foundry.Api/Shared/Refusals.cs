using System.Text.Json;
using Foundry.Application.Access;
using Foundry.Application.Access.Published;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractScores;
using Foundry.Application.Design.Published;
using Foundry.Api.ContractAudits;
using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Api.Traffic;
using Foundry.Api.Workflows;
using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Application.Shared;
using Foundry.Application.Design;
using Foundry.Application.ImportedApis;
using Foundry.Application.Proposal;
using Foundry.Application.ContractAudits;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Traffic;
using Foundry.Toolkit.Messages;

namespace Foundry.Api.Shared;

/// <summary>
/// The refusals of the core and of the entry point as HTTP answers (RFC 9457 problems), in one place, with the statuses,
/// reasons and parameters of the HTTP API contract; the detail is the reason's text in the request's language. A refusal that
/// names several things (fields, sources, credentials, findings) gives each as a parameter of its own, the detail listing
/// them for people. Four refusals carry parameters worded in that language: <c>DeliveryBlocked</c> (each failed check and
/// what it found), <c>CorrectedValueOutOfContract</c> (why the schema refuses the value), <c>HarCarriesCredentials</c>
/// (each credential the file carries) and <c>SdkRepositoryRightMissing</c> (each right missing on Azure DevOps). Any other
/// exception is no refusal: the host answers it.
/// </summary>
internal static class Refusals
{
    /// <summary>The seconds to wait for what Foundry cannot read or reach for now, unless the refusal knows better.</summary>
    private const long Unavailable = 30;

    public static RefusalAnswer? Of(Exception exception, Language language)
    {
        if (exception is RetentionDaysInvalidException retention)
        {
            // This one has no parameters, its message naming the bound it breaks.
            var message = MessageBundle.For(language).Text(RetentionDaysInvalidException.Reason + "." + retention.Bound.ToString().ToUpperInvariant(),
                retention.Text, RetentionDays.Minimum(), RetentionDays.Maximum());
            return new RefusalAnswer(Refusal.Of(StatusCodes.Status422UnprocessableEntity, RetentionDaysInvalidException.Reason, message, []));
        }

        if (exception is MalformedRequestException malformed)
        {
            return Listing(StatusCodes.Status400BadRequest, MalformedRequestException.Reason, [], malformed.Fields, Listed, language);
        }

        if (exception is BadHttpRequestException unreadable)
        {
            return OfTheHost(unreadable, language);
        }

        if (exception is DeliveryBlockedException blocked)
        {
            return Listing(StatusCodes.Status409Conflict, DeliveryBlockedException.Reason, [], [.. Failed(blocked, MessageBundle.For(language))], Checks, language);
        }

        if (exception is CorrectedValueOutOfContractException outOfContract)
        {
            var why = outOfContract.Findings.Stream().Select(finding => Conformance(finding, MessageBundle.For(language)));
            return Listing(StatusCodes.Status422UnprocessableEntity, CorrectedValueOutOfContractException.Reason, [outOfContract.Path], [.. why], Separated, language);
        }

        if (exception is HarCarriesCredentialsException credentials)
        {
            // Each credential the file carries, named in the person's language.
            var messages = MessageBundle.For(language);
            var named = credentials.Headers.Select(name => messages.Text("HarCredential.header", name))
                .Concat(credentials.QueryParameters.Select(name => messages.Text("HarCredential.queryParameter", name)));
            return Listing(StatusCodes.Status422UnprocessableEntity, HarCarriesCredentialsException.Reason, [], [.. named], Listed, language);
        }

        if (exception is ArazzoNotReadableException arazzo)
        {
            return Listing(StatusCodes.Status422UnprocessableEntity, ArazzoNotReadableException.Reason, [arazzo.Document], arazzo.Findings, Dotted, language);
        }

        if (exception is HarImportsBusyException)
        {
            return Answer(StatusCodes.Status429TooManyRequests, HarImportsBusyException.Reason, [], language) with { RetryAfterSeconds = 1 };
        }

        if (exception is TooManyRequestsException tooMany)
        {
            return Answer(StatusCodes.Status429TooManyRequests, TooManyRequestsException.Reason, [], language) with { RetryAfterSeconds = tooMany.RetryAfterSeconds };
        }

        if (exception is TooManyTokenCallsException full)
        {
            return Answer(StatusCodes.Status429TooManyRequests, TooManyTokenCallsException.Reason, [], language) with { RetryAfterSeconds = full.RetryAfterSeconds };
        }

        if (exception is PartnerCompaniesUnavailableException)
        {
            return Answer(StatusCodes.Status503ServiceUnavailable, PartnerCompaniesUnavailableException.Reason, [], language) with { RetryAfterSeconds = 1 };
        }

        if (exception is IdentityProviderUnavailableException)
        {
            return Answer(StatusCodes.Status503ServiceUnavailable, IdentityProviderUnavailableException.Reason, [], language) with { RetryAfterSeconds = 5 };
        }

        if (exception is SdkRepositoryRightMissingException rights)
        {
            return Listing(StatusCodes.Status422UnprocessableEntity, SdkRepositoryRightMissingException.Reason, [],
                [.. rights.Missing.Select(right => MessageBundle.For(language).TextOr("sdk.right." + right, right))], Listed, language);
        }

        if (OfARepositoryGiven(exception) is var (refused, items))
        {
            return Listing(StatusCodes.Status422UnprocessableEntity, refused, [], items, Listed, language);
        }

        if (exception is ClientWrittenOutsideItsFolderException outside)
        {
            return Listing(StatusCodes.Status422UnprocessableEntity, ClientWrittenOutsideItsFolderException.Reason, [outside.Folder.Value],
                [.. outside.Files.Select(file => file.Value)], Listed, language);
        }

        if (exception is ContractSourcesUnreachableException unreachable)
        {
            return Listing(StatusCodes.Status503ServiceUnavailable, "HarContractSourcesUnreachable", [], unreachable.Sources, Listed, language)
                with
            { RetryAfterSeconds = 30 };
        }

        if (exception is TooManyJoinRequestsException joins)
        {
            return Answer(StatusCodes.Status429TooManyRequests, TooManyJoinRequestsException.Reason, [JoinRequests.MostInADay], language) with { RetryAfterSeconds = joins.RetryAfterSeconds };
        }

        return Mapped(exception) is var (status, reason, parameters)
            ? Answer(status, reason, parameters, language) with { RetryAfterSeconds = status == StatusCodes.Status503ServiceUnavailable ? Unavailable : null }
            : null;
    }

    /// <summary>What a repository given to Foundry holds in excess, or the rights it lacks there, each named.</summary>
    private static (string Reason, IReadOnlyList<string> Items)? OfARepositoryGiven(Exception exception) => exception switch
    {
        SdkRepositoryNotEmptyException filled => (SdkRepositoryNotEmptyException.Reason, filled.Extra),
        SandboxRightMissingException lacking => (SandboxRightMissingException.Reason, lacking.Missing),
        SandboxRepositoryNotDedicatedException shared => (SandboxRepositoryNotDedicatedException.Reason, shared.Extra),
        _ => null,
    };

    /// <summary>Each failed check and what it found, one line each: « Contract valid — a.yaml: invalid contract (…) ».</summary>
    private static IEnumerable<string> Failed(DeliveryBlockedException blocked, MessageBundle messages) => blocked.Failed().Select(result =>
        CheckLine(messages.Text("check." + result.Check.Code()), result.Findings.Where(finding => finding.Reason.Fails())
            .Select(finding => messages.Text("finding." + finding.Reason.Code(), finding.Path(), finding.Detail()))));

    // Stryker disable once String : the wording of a line written for people; the check and its findings are worded in the request's language
    private static string CheckLine(string check, IEnumerable<string> findings) => check + " — " + string.Join("; ", findings);

    // Stryker disable once String : the wording of the detail, written for people; the parameters carry the items one by one
    private static string Listed(IEnumerable<string> items) => string.Join(", ", items);

    // Stryker disable once String : the wording of the detail, written for people; the parameters carry the items one by one
    private static string Separated(IEnumerable<string> items) => string.Join("; ", items);

    // Stryker disable once String : the wording of the detail, written for people; the parameters carry the items one by one
    private static string Dotted(IEnumerable<string> items) => string.Join(" · ", items);

    // Stryker disable once String : the wording of the detail, written for people; the parameters carry the failed checks one by one
    private static string Checks(IEnumerable<string> items) => string.Join(" ; ", items);

    /// <summary>
    /// What the host does not read, said as the entry point says its own refusals: a body that comes too slowly (<c>RequestTooSlow</c>,
    /// 408), one too long (<c>RequestTooLarge</c>, 413), a type of
    /// content the operation does not read (<c>UnsupportedMediaType</c>, 415), and any other body as a <c>MalformedRequest</c> that names the
    /// field where the reading of the JSON stopped, or else <c>body</c>.
    /// </summary>
    private static RefusalAnswer OfTheHost(BadHttpRequestException unreadable, Language language) => unreadable.StatusCode switch
    {
        StatusCodes.Status408RequestTimeout => Answer(StatusCodes.Status408RequestTimeout, "RequestTooSlow", [], language),
        StatusCodes.Status413PayloadTooLarge => Answer(StatusCodes.Status413PayloadTooLarge, "RequestTooLarge", [], language),
        StatusCodes.Status415UnsupportedMediaType => Answer(StatusCodes.Status415UnsupportedMediaType, "UnsupportedMediaType", [], language),
        _ => Of(new MalformedRequestException(StoppedAt(unreadable.InnerException as JsonException)), language)!,
    };

    /// <summary>The field a JSON path leads to: <c>query[0].name</c> for <c>$.query[0].name</c>.</summary>
    private static string StoppedAt(JsonException? json) => json?.Path?[1..].TrimStart('.') is { Length: > 0 } field ? field : "body";

    /// <summary>
    /// A refusal that names several items: its parameters the leading ones then each item, its detail the reason's text
    /// with the leading parameters and the items listed as one, last.
    /// </summary>
    private static RefusalAnswer Listing(int status, string reason, string[] leading, IReadOnlyList<string> items, Func<IEnumerable<string>, string> list,
        Language language) =>
        new(Refusal.Of(status, reason, MessageBundle.For(language).Text(reason, [.. leading, list(items)]), [.. leading, .. items]));

    /// <summary>A broken constraint: « outside the enum S, M, L », and where under the value when not at the value itself.</summary>
    internal static string Conformance(ConformanceFinding finding, MessageBundle messages)
    {
        var text = messages.Text("conformance." + finding.Reason.Code(), finding.Detail.Allowed.Value).Trim();
        var location = finding.Detail.Location.Value;
        return location.Length == 0 ? text : text + " " + messages.Text("conformance.at", location);
    }

    /// <summary>A language as a person names it: <c>csharp</c> is .NET.</summary>
    private static string LanguageName(ClientLanguage language) => language == ClientLanguage.CSharp ? ".NET" : char.ToUpperInvariant(language.Value[0]) + language.Value[1..];

    private static RefusalAnswer Answer(int status, string reason, object[] parameters, Language language) =>
        new(Refusal.Of(status, reason, MessageBundle.For(language).Text(reason, parameters), [.. parameters.Select(Text)]));

    // Stryker disable once String : Convert.ToString gives null only for a value whose ToString does, which no parameter of a refusal is
    private static string Text(object parameter) => Convert.ToString(parameter, System.Globalization.CultureInfo.InvariantCulture) ?? "null";

    private static (int Status, string Reason, object[] Parameters)? Mapped(Exception exception) => exception switch
    {
        // Entry point: the caller's team space and rights.
        NotATeamSpaceMemberException refusal => (403, NotATeamSpaceMemberException.Reason, [refusal.TeamSpace]),
        // The personal tokens (A6.1): created by a person, then refused to a call.
        WebSignInRequiredException => (403, WebSignInRequiredException.Reason, []),
        TokenNameUnreadableException => (422, TokenNameUnreadableException.Reason, []),
        TokenPermissionUnreadableException => (422, TokenPermissionUnreadableException.Reason, []),
        TokenDurationRefusedException duration => (422, TokenDurationRefusedException.Reason, [TokenDuration.Shortest, duration.Longest]),
        TokenPermissionNotAllowedException => (422, TokenPermissionNotAllowedException.Reason, []),
        SpaceAdministrationMissingException refusal => (403, SpaceAdministrationMissingException.Reason, [refusal.TeamSpace]),
        PersonalTokensClosedException => (403, PersonalTokensClosedException.Reason, []),
        TokenPolicyNotKeptException => (503, TokenPolicyNotKeptException.Reason, []),
        PersonalTokensUnreadableException => (503, PersonalTokensUnreadableException.Reason, []),
        PersonalTokenRefusedException => (401, PersonalTokenRefusedException.Reason, []),
        PersonalTokenRevokedException => (401, PersonalTokenRevokedException.Reason, []),
        PersonalTokenNotFoundException => (404, PersonalTokenNotFoundException.Reason, []),
        PersonalTokenExpiredException => (401, PersonalTokenExpiredException.Reason, []),
        PersonalTokenAsleepException => (401, PersonalTokenAsleepException.Reason, []),
        PersonalTokenNotAcceptedException => (403, PersonalTokenNotAcceptedException.Reason, []),
        TokenPermissionMissingException missing => (403, missing.Message, []),
        ReviewNeedsAPersonException => (403, ReviewNeedsAPersonException.Reason, []),
        // The agents (A6.5): connected by their person, then refused what was not ticked.
        AgentNotConnectedException => (401, AgentNotConnectedException.Reason, []),
        AgentNotRecognisedException => (403, AgentNotRecognisedException.Reason, []),
        AgentMayNotProposeException => (403, AgentMayNotProposeException.Reason, []),
        AgentMayNotAdministerException => (403, AgentMayNotAdministerException.Reason, []),
        AgentAdministrationTooLongException => (422, AgentAdministrationTooLongException.Reason, [AgentAdministration.MostDays]),
        AgentNotAcceptedException => (403, AgentNotAcceptedException.Reason, []),
        AgentSpaceClosedException => (403, AgentSpaceClosedException.Reason, []),
        AgentNotWaitingException => (404, AgentNotWaitingException.Reason, []),
        AgentNotFoundException => (404, AgentNotFoundException.Reason, []),
        AgentHistoryUnreadableException => (503, AgentHistoryUnreadableException.Reason, []),
        AgentConnectionsUnreadableException => (503, AgentConnectionsUnreadableException.Reason, []),
        // The creations asked with an idempotency key.
        SettingChangedException => (412, SettingChangedException.Reason, []),
        IdempotencyKeyReusedException => (422, IdempotencyKeyReusedException.Reason, []),
        FirstCallRunningException => (409, FirstCallRunningException.Reason, []),
        SecretShownOnceException => (409, SecretShownOnceException.Reason, []),
        // The requests to join a team space (A2.10, A2.11).
        AddressNotVerifiedException => (403, AddressNotVerifiedException.Reason, []),
        AlreadyInTeamSpaceException refusal => (409, AlreadyInTeamSpaceException.Reason, [refusal.Space.Value]),
        JoinRequestAlreadyWaitingException => (409, JoinRequestAlreadyWaitingException.Reason, []),
        JoinRequestNotWaitingException => (404, JoinRequestNotWaitingException.Reason, []),
        JoinRequestsUnreadableException => (503, JoinRequestsUnreadableException.Reason, []),
        // The organisations of Azure DevOps whose pipelines Foundry trusts (EP-007).
        ForgeOrganisationIdUnreadableException => (422, ForgeOrganisationIdUnreadableException.Reason, []),
        ForgeOrganisationNameUnreadableException => (422, ForgeOrganisationNameUnreadableException.Reason, []),
        ForgeOrganisationNotFoundException => (422, ForgeOrganisationNotFoundException.Reason, []),
        ForgeIssuerMismatchException => (422, ForgeIssuerMismatchException.Reason, []),
        ForgeIssuerUnreachableException => (503, ForgeIssuerUnreachableException.Reason, []),
        ForgeOrganisationAlreadyDeclaredException refusal => (409, ForgeOrganisationAlreadyDeclaredException.Reason, [refusal.Declared.Value]),
        ForgeOrganisationNameTakenException refusal => (409, ForgeOrganisationNameTakenException.Reason, [refusal.Holder.Name.Value, refusal.Holder.Id.Text]),
        ForgeOrganisationNotDeclaredException => (404, ForgeOrganisationNotDeclaredException.Reason, []),
        TrustedForgesUnreadableException => (503, TrustedForgesUnreadableException.Reason, []),
        // The pipelines trusted to read the contract of an API (EP-007).
        PipelineNotTrustedException refusal => (404, PipelineNotTrustedException.Reason, [refusal.Api.Value]),
        PipelinesReservedException refusal => (403, PipelinesReservedException.Reason, [refusal.Api.Value]),
        PipelineRepositoryNotBoundException refusal => (422, PipelineRepositoryNotBoundException.Reason, [refusal.Repository.Value]),
        PipelineRepositoryNotReadableException refusal => (422, PipelineRepositoryNotReadableException.Reason, [refusal.Repository.Value]),
        PipelineAlreadyAuthorisedException refusal => (409, PipelineAlreadyAuthorisedException.Reason, [refusal.Repository.Value]),
        PipelineNotAuthorisedException => (404, PipelineNotAuthorisedException.Reason, []),
        PipelineContractNotInForceException refusal => (409, PipelineContractNotInForceException.Reason, [refusal.Api.Value]),
        PipelineContractUnreadableException refusal => (503, PipelineContractUnreadableException.Reason, [refusal.Api.Value]),
        PipelineForgeUnavailableException => (503, PipelineForgeUnavailableException.Reason, []),
        TrustedPipelinesUnreadableException => (503, TrustedPipelinesUnreadableException.Reason, []),
        SdkPipelineRevocationsUnreadableException => (503, SdkPipelineRevocationsUnreadableException.Reason, []),
        SpaceIdentifierTakenException => (409, SpaceIdentifierTakenException.Reason, []),
        SpaceJournalDamagedException => (503, SpaceJournalDamagedException.Reason, []),
        SpaceIdentifierReservedException refusal => (422, SpaceIdentifierReservedException.Reason, [refusal.Space.Value]),
        SpaceIdentifierUnreadableException => (422, SpaceIdentifierUnreadableException.Reason, []),
        SpaceNameUnreadableException => (422, SpaceNameUnreadableException.Reason, []),
        SpaceUnknownException refusal => (404, SpaceUnknownException.Reason, [refusal.Space.Value]),
        SpaceOwnsApisException { Apis: var apis } refusal => (409, refusal.Message, [apis.Told.Count, string.Join(", ", apis.Told.Select(api => api.Value)), apis.Untold]),
        SpaceAlreadyArchivedException refusal => (409, SpaceAlreadyArchivedException.Reason, [refusal.Space.Value]),
        SpaceArchivedException refusal => (409, SpaceArchivedException.Reason, [refusal.Space.Value]),
        SpaceNotArchivedException refusal => (404, SpaceNotArchivedException.Reason, [refusal.Space.Value]),
        ArchivedSpacesUnreadableException => (503, ArchivedSpacesUnreadableException.Reason, []),
        // The repositories an administrator attaches to a team space (A2.8).
        AttachedSpaceUnknownException refusal => (404, AttachedSpaceUnknownException.Reason, [refusal.Space]),
        RepositoryNameUnreadableException => (422, RepositoryNameUnreadableException.Reason, []),
        RepositoryAlreadyAttachedException => (409, RepositoryAlreadyAttachedException.Reason, []),
        RepositoryAttachedElsewhereException refusal => (409, RepositoryAttachedElsewhereException.Reason, [Names(refusal.Owners)]),
        RepositoryCoveredElsewhereException refusal => (409, RepositoryCoveredElsewhereException.Reason, [Names(refusal.Owners)]),
        RepositoryNotedByArchivedException refusal => (409, refusal.Message, [Names(refusal.Spaces)]),
        RepositoryBoundByConfigurationException => (409, RepositoryBoundByConfigurationException.Reason, []),
        RepositoryNotAttachedException => (404, RepositoryNotAttachedException.Reason, []),
        TeamRepositoriesUnreadableException => (503, TeamRepositoriesUnreadableException.Reason, []),
        // The APIs an administrator assigns to a team space (A4.1, A4.3).
        AssignedApiUnknownException refusal => (404, AssignedApiUnknownException.Reason, [refusal.Api]),
        ApiAlreadyAssignedException => (409, ApiAlreadyAssignedException.Reason, []),
        ApiNotAssignedException => (404, ApiNotAssignedException.Reason, []),
        ApiOpenToPartnersException refusal => (409, ApiOpenToPartnersException.Reason, [string.Join(", ", refusal.Partners.Select(partner => partner.Name))]),
        PartnersLoseAccessException refusal => (409, PartnersLoseAccessException.Reason, [LostText(refusal.Lost), .. refusal.Lost.SelectMany(lost => lost.Keys())]),
        ApiReadByPartnersException refusal => (409, refusal.Message, [string.Join(", ", refusal.Partners.Select(partner => partner.Name))]),
        ApiAlreadyDeletedException => (409, ApiAlreadyDeletedException.Reason, []),
        ApiNotDeletedException => (404, ApiNotDeletedException.Reason, []),
        DeletedApisUnreadableException => (503, DeletedApisUnreadableException.Reason, []),
        ApiAssignmentsUnreadableException => (503, ApiAssignmentsUnreadableException.Reason, []),
        // The claims on the APIs without owner (A4.4, A4.5).
        ClaimNeedsAPersonException => (403, ClaimNeedsAPersonException.Reason, []),
        ClaimedApiUnknownException refusal => (404, ClaimedApiUnknownException.Reason, [refusal.Api.Value]),
        ClaimedApiOwnedException refusal => (409, ClaimedApiOwnedException.Reason, [refusal.Api.Value]),
        ApiClaimAlreadyWaitingException => (409, ApiClaimAlreadyWaitingException.Reason, []),
        ApiClaimNotWaitingException => (404, ApiClaimNotWaitingException.Reason, []),
        ApiClaimsUnreadableException => (503, ApiClaimsUnreadableException.Reason, []),
        // The validation by another team (A4.6, A4.7, A4.8): what only an administrator decides conflicts with the claim, the rest is about the person.
        ClaimNotTheirsToValidateException { Obstacle: ClaimObstacle.SeveralTeamsClaim or ClaimObstacle.ClaimKeptForAdministrator } refusal => (409, refusal.Message, []),
        ClaimNotTheirsToValidateException refusal => (403, refusal.Message, []),
        OtherTeamValidationUnreadableException => (503, OtherTeamValidationUnreadableException.Reason, []),
        ApiNotOwnedBySpaceException refusal => (404, ApiNotOwnedBySpaceException.Reason, [refusal.Api.Value, refusal.Space.Value]),
        PartnersManagementMissingException refusal => (403, PartnersManagementMissingException.Reason, [refusal.TeamSpace]),
        ApiManagementMissingException refusal => (403, ApiManagementMissingException.Reason, [refusal.TeamSpace]),
        TrafficChangeMissingException refusal => (403, TrafficChangeMissingException.Reason, [refusal.TeamSpace]),
        ContextManagementMissingException refusal => (403, ContextManagementMissingException.Reason, [refusal.TeamSpace]),
        MembersManagementMissingException refusal => (403, MembersManagementMissingException.Reason, [refusal.TeamSpace]),
        ReaderMayNotChangeException refusal => (403, ReaderMayNotChangeException.Reason, [refusal.TeamSpace]),
        NotAnAdministratorException => (403, NotAnAdministratorException.Reason, []),
        NotAnInternalUserException => (403, NotAnInternalUserException.Reason, []),
        NotAPartnerException => (403, NotAPartnerException.Reason, []),
        TeamSpaceNotChosenException => (400, TeamSpaceNotChosenException.Reason, [CallerTeamSpace.Header]),
        ContractFileMissingException => (400, ContractFileMissingException.Reason, []),
        PullRequestTextMissingException => (400, PullRequestTextMissingException.Reason, []),
        PreviewDigestMissingException => (400, PreviewDigestMissingException.Reason, []),

        // The catalogue: the page of an API and of one of its operations (FR-103).
        AgentCardNotFoundException refusal => (404, AgentCardNotFoundException.Reason, [refusal.Api.Value]),
        ApiGuideNotFoundException refusal => (404, ApiGuideNotFoundException.Reason, [refusal.Api.Value, refusal.Guide]),
        ApiNotInCatalogueException refusal => (404, ApiNotInCatalogueException.Reason, [refusal.Api.Value]),
        SdkApiUnknownException refusal => (404, SdkApiUnknownException.Reason, [refusal.Api.Value]),
        VersionNotKnownException refusal => (404, VersionNotKnownException.Reason, [refusal.Api.Value, refusal.Asked, .. refusal.Known]),
        OperationNotFoundException refusal => (404, OperationNotFoundException.Reason, [refusal.Api.Value, refusal.Operation, .. refusal.Known]),
        ExampleNotTryableException refusal => (404, ExampleNotTryableException.Reason, [refusal.Api.Value, refusal.Operation, refusal.Example]),
        TrialValueRefusedException refusal => (422, TrialValueRefusedException.Reason, [refusal.Name]),
        TrialBodyTooLongException => (413, TrialBodyTooLongException.Reason, [Text(TrialChanges.LongestKibibytes)]),
        MigrationGuideNotFoundException refusal => (404, MigrationGuideNotFoundException.Reason, [refusal.Api.Value, refusal.Guide]),
        MigrationGuideAlreadyReviewedException refusal => (409, MigrationGuideAlreadyReviewedException.Reason, [refusal.Api.Value, refusal.Guide]),
        ServiceEndVersionUnknownException refusal => (404, ServiceEndVersionUnknownException.Reason, [refusal.Api.Value, refusal.Version.Value]),
        ServiceEndReservedToOwnerTeamException refusal => (403, ServiceEndReservedToOwnerTeamException.Reason, [refusal.Api.Value]),
        VisibilityReservedToOwnerTeamException refusal => (403, VisibilityReservedToOwnerTeamException.Reason, [refusal.Api.Value]),
        RecetteReservedToOwnerTeamException refusal => (403, RecetteReservedToOwnerTeamException.Reason, [refusal.Api.Value]),
        RecetteAddressRefusedException => (422, RecetteAddressRefusedException.Reason, []),
        ServiceEndPassedException refusal => (409, ServiceEndPassedException.Reason, [refusal.Version.Value, Day(refusal.Until)]),
        ServiceEndInThePastException refusal => (422, ServiceEndInThePastException.Reason, [Day(refusal.Until), Day(refusal.Today)]),
        MockAddressUnknownException => (404, MockAddressUnknownException.Reason, []),
        ContractTextNotOfferedException refusal => (422, ContractTextNotOfferedException.Reason, [refusal.Api.Value]),
        ContractOnlyProposedException refusal => (409, ContractOnlyProposedException.Reason, [refusal.Api.Value]),
        CatalogueContractUnavailableException => (503, CatalogueContractUnavailableException.Reason, []),
        PartnerContractNotReadyException refusal => (503, PartnerContractNotReadyException.Reason, [refusal.Api.Value]),
        PartnerContractUnavailableException refusal => (404, PartnerContractUnavailableException.Reason, [refusal.Api.Value]),
        ContractVersionNotServedException refusal => (404, ContractVersionNotServedException.Reason, [refusal.Api.Value, refusal.Version.Value]),

        // SDK repositories (EP-007): the language, then the gift of a repository.
        ClientLanguageNotAvailableException refusal => (400, ClientLanguageNotAvailableException.Reason, [refusal.Language]),
        ClientLanguageNotOfferedException refusal => (409, ClientLanguageNotOfferedException.Reason, [refusal.Language.Value, refusal.Offered]),
        SdkRepositoryAlreadyGivenException refusal => (409, SdkRepositoryAlreadyGivenException.Reason,
            [refusal.Repository.Value, refusal.Holder.Api.Value, LanguageName(refusal.Holder.Language)]),
        SdkTargetAlreadyServedException refusal => (409, SdkTargetAlreadyServedException.Reason,
            [refusal.Target.Api.Value, LanguageName(refusal.Target.Language), refusal.Repository.Value]),
        SdkRepositoryNotReachableException refusal => (422, refusal.Code, [refusal.Repository.Value]),
        SdkPipelineRefusedException refusal => (422, SdkPipelineRefusedException.Reason, [refusal.Repository.Value]),
        SdkLanguageNotOnForgeException refusal => (422, SdkLanguageNotOnForgeException.Reason, [LanguageName(refusal.Language), refusal.Forge.DisplayName]),
        SdkRepositoryForgeNotServedException refusal => (422, SdkRepositoryForgeNotServedException.Reason, [refusal.Named]),
        SdkForgeTokenRefusedException refusal => (422, SdkForgeTokenRefusedException.Reason, [refusal.Forge.DisplayName]),
        SdkInitialisationOvertakenException refusal => (409, SdkInitialisationOvertakenException.Reason, [refusal.Repository.Value]),
        SdkRepositoryForgeUnavailableException refusal => (503, SdkRepositoryForgeUnavailableException.Reason, [refusal.Forge.DisplayName]),
        SdkInitialisationReservedToOwnerTeamException refusal => (403, SdkInitialisationReservedToOwnerTeamException.Reason, [refusal.Api.Value]),
        SdkRepositoryNotGivenException refusal => (404, SdkRepositoryNotGivenException.Reason,
            [refusal.Target.Api.Value, LanguageName(refusal.Target.Language)]),
        SdkRepositoryAlreadyInitialisedException refusal => (409, SdkRepositoryAlreadyInitialisedException.Reason,
            [refusal.Repository.Value, refusal.Contract.Value]),
        ClientGeneratorMissingException refusal => (503, ClientGeneratorMissingException.Reason, [refusal.Expected.Value]),
        ClientGenerationFailedException refusal => (422, ClientGenerationFailedException.Reason, [refusal.ExitCode]),
        ClientFolderLinkedException refusal => (422, ClientFolderLinkedException.Reason, [refusal.Link]),
        SdkRepositoryStateUnknownException refusal => (503, SdkRepositoryStateUnknownException.Reason, [refusal.Repository.Forge.DisplayName]),
        SdkContractNotInForceException refusal => (409, SdkContractNotInForceException.Reason, [refusal.Api.Value]),
        SdkContractReservedException refusal => (403, SdkContractReservedException.Reason, [refusal.Api.Value]),
        SdkContractNotImportedException refusal => (404, SdkContractNotImportedException.Reason, [refusal.Api.Value]),
        ContractCommitInvalidException => (400, ContractCommitInvalidException.Reason, []),
        SdkContractUnreadableException refusal => (503, SdkContractUnreadableException.Reason, [refusal.Api.Value]),

        // The openings to partner companies (FR-601) and the « Portail partenaires »: an API not open answers as one that
        // exists nowhere, with nothing of the address asked (NFR-07, Q5).
        PartnerOpeningReservedToOwnerTeamException refusal => (403, PartnerOpeningReservedToOwnerTeamException.Reason, [refusal.Api.Value]),
        PartnerCompanyUnknownException refusal => (404, PartnerCompanyUnknownException.Reason, [refusal.Company]),
        PartnerMaskTargetUnknownException refusal => (404, PartnerMaskTargetUnknownException.Reason, [refusal.Operation]),
        PartnerMaskRequiredFieldException refusal => (422, PartnerMaskRequiredFieldException.Reason, [refusal.Field, refusal.Operation]),
        SandboxForgeNotServedException refusal => (422, SandboxForgeNotServedException.Reason, [refusal.Forge.DisplayName]),
        SandboxForgeUnavailableException refusal => (503, SandboxForgeUnavailableException.Reason, [refusal.Forge.DisplayName]),
        SandboxRepositoryNotReachableException refusal => (422, SandboxRepositoryNotReachableException.Reason, [refusal.Repository.Value]),
        PartnerIssuerReservedException => (422, PartnerIssuerReservedException.Reason, []),
        PartnerIssuerUnreadableException => (422, PartnerIssuerUnreadableException.Reason, []),
        PartnerAdministratorUnreadableException => (422, PartnerAdministratorUnreadableException.Reason, []),
        PartnerCompanyNameUnreadableException => (422, PartnerCompanyNameUnreadableException.Reason, []),
        PartnerIssuerTakenException refusal => (409, PartnerIssuerTakenException.Reason, [refusal.Company]),
        PartnerCompanyAlreadyDeclaredException refusal => (409, PartnerCompanyAlreadyDeclaredException.Reason, [refusal.Company]),
        PartnerPortalAddressUnreadableException => (422, PartnerPortalAddressUnreadableException.Reason, []),
        PartnerPortalAddressTakenException refusal => (409, PartnerPortalAddressTakenException.Reason, [refusal.Company]),
        PartnerCompanySeededException refusal => (409, PartnerCompanySeededException.Reason, [refusal.Company]),
        PartnerCompanyChangedException refusal => (409, PartnerCompanyChangedException.Reason, [refusal.Company]),
        PartnerFileUnreadableException => (422, PartnerFileUnreadableException.Reason, []),
        PartnerFileVersionUnknownException refusal => (422, PartnerFileVersionUnknownException.Reason, [refusal.Version]),
        PartnerFileTooLargeException refusal => (413, PartnerFileTooLargeException.Reason, [refusal.Kibibytes]),
        PartnerOpeningNotAwaitedException refusal => (409, PartnerOpeningNotAwaitedException.Reason, [refusal.Api.Value, refusal.Company]),
        CatalogueNotReadYetException => (503, CatalogueNotReadYetException.Reason, []),
        PartnerPageNotFoundException => (404, PartnerPageNotFoundException.Reason, []),

        // Contracts.
        ContractNoLongerFoundException refusal => (404, ContractNoLongerFoundException.Reason, [refusal.Contract]),
        ContractNotReadableException refusal => (422, ContractNotReadableException.Code, [refusal.Reason.Code()]),
        ContractNotSelfContainedException refusal => (422, ContractNotSelfContainedException.Reason, [refusal.Reference]),
        ContractNotSupportedException => (422, ContractNotSupportedException.Reason, []),
        ContractWithoutOperationException => (422, ContractWithoutOperationException.Reason, []),
        DuplicateOperationException refusal => (422, DuplicateOperationException.Reason, [refusal.Operation.Value]),
        MicrocksUnavailableException => (503, MicrocksUnavailableException.Reason, []),
        MicrocksAccessRefusedException => (403, MicrocksAccessRefusedException.Reason, []),
        ImportedContractsUnavailableException => (503, ImportedContractsUnavailableException.Reason, []),
        ImportedApisUnavailableException => (503, ImportedApisUnavailableException.Reason, []),
        ImportedContractNotSupportedException => (422, ImportedContractNotSupportedException.Reason, []),
        ImportedApiNotFoundException refusal => (404, ImportedApiNotFoundException.Reason, [refusal.Api.DisplayName()]),
        RepositoryLocationInvalidException refusal => (400, RepositoryLocationInvalidException.Reason, [refusal.Text]),
        RepositoryContractNotFoundException refusal => (404, RepositoryContractNotFoundException.Reason,
            [refusal.Location.Path.Value, refusal.Location.Branch.Branch.Value, refusal.Location.Branch.Repository.Value]),
        RepositoryUnavailableException refusal => (503, RepositoryUnavailableException.Reason, [refusal.Forge.DisplayName]),
        RepositoryFilesUnavailableException refusal => (503, RepositoryFilesUnavailableException.Reason, [refusal.Forge.DisplayName]),
        GraphQlSchemaTooLargeException refusal => (422, GraphQlSchemaTooLargeException.Reason, [refusal.Characters]),
        GraphQlSchemaUnnamedException => (422, GraphQlSchemaUnnamedException.Reason, []),
        ProtoSyntaxNotImportedException => (422, ProtoSyntaxNotImportedException.Reason, []),
        TechniqueNotForGraphQlException refusal => (422, TechniqueNotForGraphQlException.Reason, [refusal.Technique]),
        TechniqueNotForGrpcException refusal => (422, TechniqueNotForGrpcException.Reason, [refusal.Technique]),
        TechniqueNotForEventsException refusal => (422, TechniqueNotForEventsException.Reason, [refusal.Technique]),
        TechniqueNotSupportedException refusal => (422, TechniqueNotSupportedException.Reason, [refusal.Technique]),
        ContractFilePatternInvalidException refusal => (400, ContractFilePatternInvalidException.Reason, [refusal.Text]),

        // Contract audits and their corrections (E1.9, E1.15, E1.18).
        ContractAuditNotFoundException refusal => (404, ContractAuditNotFoundException.Reason, [refusal.Contract]),
        AuditRulesInvalidException refusal => (422, AuditRulesInvalidException.Reason, [refusal.Entry]),
        AuditRulesNotReadableException => (422, AuditRulesNotReadableException.Reason, []),
        AuditRulesUnreadableException => (422, AuditRulesUnreadableException.Reason, []),
        ContractIsSecondarySourceException refusal => (409, ContractIsSecondarySourceException.Reason, [refusal.Contract, refusal.Primary]),
        ContractNotInRepositoryException refusal => (409, ContractNotInRepositoryException.Reason, [refusal.Contract]),
        ContractCorrectionEmptyException refusal => (409, ContractCorrectionEmptyException.Reason, [refusal.Contract]),
        ContractCorrectionOutdatedException refusal => (409, ContractCorrectionOutdatedException.Reason, [refusal.Contract]),

        // API ownership (§11 Isolation): a repository outside the binding answers as one that does not exist.
        ApiOwnedByAnotherTeamException refusal => (403, ApiOwnedByAnotherTeamException.Reason, [refusal.Api.DisplayName(), Teams(refusal.Owner)]),
        ApiWithoutOwnerException refusal => (403, ApiWithoutOwnerException.Reason, [refusal.Api.Value]),
        ApiOwnerUnknownException refusal => (403, ApiOwnerUnknownException.Reason, [refusal.Api.DisplayName()]),
        RepositoryOwnedByAnotherTeamException refusal => (403, RepositoryOwnedByAnotherTeamException.Reason, [refusal.Repository.Value, Teams(refusal.Owner)]),
        RepositoryNotReachedException refusal => (404, RepositoryNotReachedException.Reason, [refusal.Repository.Value]),

        // Forges.
        ForgePermissionMissingException refusal => (403, ForgePermissionMissingException.Reason, [refusal.Permission]),
        ForgeRepositoryNotFoundException refusal => (404, ForgeRepositoryNotFoundException.Reason, [refusal.Base.Repository.Value, refusal.Base.Branch.Value]),
        PullRequestBranchExistsException refusal => (409, PullRequestBranchExistsException.Reason, [refusal.Branch.Value]),
        OpenedPullRequestNotFoundException refusal => (404, OpenedPullRequestNotFoundException.Reason, [refusal.Subject]),
        PullRequestNotFoundException refusal => (404, PullRequestNotFoundException.Reason, [refusal.PullRequest.Value]),
        PullRequestMergedException refusal => (409, PullRequestMergedException.Reason, [refusal.Address]),
        ForgeUnavailableException refusal => (503, ForgeUnavailableException.Reason, [refusal.Forge.DisplayName]),
        ForgeRulesRefusedException refusal => (409, ForgeRulesRefusedException.Reason, [refusal.Branch.Value]),
        PullRequestRefusedException refusal => (409, PullRequestRefusedException.Reason, [refusal.Forge.DisplayName, refusal.Branch.Value]),
        TeamFolderOutdatedException refusal => (409, TeamFolderOutdatedException.Reason, [refusal.Path, refusal.Base.Branch.Value, refusal.Base.Repository.Value]),

        // Proposals and their review.
        ApprovalRefusedException refusal => (409, ApprovalRefusedException.Reason, [refusal.PendingCount]),
        ArchiveUnavailableException => (409, ArchiveUnavailableException.Reason, []),
        ProposalAlreadyApprovedException => (409, ProposalAlreadyApprovedException.Reason, []),
        ProposalChangedMeanwhileException => (409, ProposalChangedMeanwhileException.Reason, []),
        ReviewItemNotFoundException => (404, ReviewItemNotFoundException.Reason, []),
        AutomaticAcceptanceNotFoundException => (409, AutomaticAcceptanceNotFoundException.Reason, []),
        ProposalDeliveredException refusal => (409, ProposalDeliveredException.Reason, [refusal.PullRequest]),
        ProposalNotFoundException => (404, ProposalNotFoundException.Reason, []),
        NoContractToEvolveException refusal => (404, NoContractToEvolveException.Reason, [refusal.Api.Value]),
        ContractToEvolveUnreadableException refusal => (503, ContractToEvolveUnreadableException.Reason, [refusal.Api.Value]),
        EvolutionPassageNotFoundException refusal => (422, EvolutionPassageNotFoundException.Reason, [refusal.Edit]),
        EvolutionPassageAmbiguousException refusal => (422, EvolutionPassageAmbiguousException.Reason, [refusal.Edit]),
        EvolutionChangesNothingException refusal => (422, EvolutionChangesNothingException.Reason, [refusal.Edit]),
        EvolutionEditsOverlapException refusal => (422, EvolutionEditsOverlapException.Reason, [refusal.Edits.Former, refusal.Edits.Next]),
        EvolutionBreaksContractException refusal => (422, EvolutionBreaksContractException.Reason, [refusal.Api.Value]),
        TooManyEvolutionsInReviewException refusal => (409, TooManyEvolutionsInReviewException.Reason, [refusal.Api.Value, EvolutionsInReview.Most]),
        EvolutionReservedToOwnerTeamException => (404, EvolutionReservedToOwnerTeamException.Reason, []),
        EvolutionAlreadyDecidedException refusal => (409, EvolutionAlreadyDecidedException.Reason, [refusal.Api.Value]),
        EvolutionOutdatedException refusal => (409, EvolutionOutdatedException.Reason, [refusal.Api.Value]),
        ContractFileNotFoundException refusal => (409, ContractFileNotFoundException.Reason, [refusal.Api.Value]),
        ProposedContractNotFoundException => (404, ProposedContractNotFoundException.Reason, []),
        ProposedContractAlreadyDecidedException => (409, ProposedContractAlreadyDecidedException.Reason, []),
        TeamFolderUnchangedException refusal => (422, TeamFolderUnchangedException.Reason, [refusal.Path.Value]),
        TeamFolderUnreadableException => (422, TeamFolderUnreadableException.Reason, []),
        TeamFolderNotWritableException => (503, TeamFolderNotWritableException.Reason, []),
        PullRequestDescriptionFrozenException => (409, PullRequestDescriptionFrozenException.Reason, []),
        PullRequestTitleMissingException => (422, PullRequestTitleMissingException.Reason, []),
        PullRequestTitleInvalidException refusal => (422, PullRequestTitleInvalidException.Reason, [refusal.Limit]),
        PullRequestBodyTooLongException refusal => (422, PullRequestBodyTooLongException.Reason, [refusal.Limit]),
        CorrectedValueNotTracedException refusal => (422, CorrectedValueNotTracedException.Reason, [refusal.Path]),
        CorrectedPathNotWritableException refusal => (422, CorrectedPathNotWritableException.Reason, [refusal.Path]),

        // Team settings and folder.
        TeamSpaceConfiguredInRepositoryException => (409, TeamSpaceConfiguredInRepositoryException.Reason, []),
        DeliveryChannelNotSupportedException refusal => (400, DeliveryChannelNotSupportedException.Reason, [refusal.Value]),
        ReceivedTooLongException tooLong => (400, tooLong.Message, [tooLong.Place, tooLong.Most]),
        MicrocksAddressInvalidException => (400, MicrocksAddressInvalidException.Reason, []),
        SeedMissingException refusal => (422, SeedMissingException.Reason, [refusal.File, refusal.Key]),
        PullRequestLanguageNotSupportedException refusal => (422, PullRequestLanguageNotSupportedException.Reason, [refusal.Language]),
        ExamplesModeNotSupportedException refusal => (422, ExamplesModeNotSupportedException.Reason, [refusal.Mode]),
        DictionaryNotReadableException refusal => (422, DictionaryNotReadableException.Reason, [refusal.Name.Value]),
        TeamDictionaryNotReadableException refusal => (422, TeamDictionaryNotReadableException.Reason, [refusal.Dictionary]),
        LearnedValueNotFoundException refusal => (404, LearnedValueNotFoundException.Reason, [refusal.Field, refusal.Value]),
        TeamMemoryFullException refusal => (409, TeamMemoryFullException.Reason, [refusal.TeamSpaceId.Value]),
        ObservedValueNotFoundException refusal => (404, ObservedValueNotFoundException.Reason, [refusal.Field ?? string.Empty, refusal.Value ?? string.Empty]),
        MemoryFileNotReadableException refusal => (422, MemoryFileNotReadableException.Reason, [refusal.Name.Value]),
        DictionaryNotFoundException refusal => (404, DictionaryNotFoundException.Reason, [refusal.Name]),
        DictionaryLineEmptyException refusal => (422, DictionaryLineEmptyException.Reason, [refusal.Name.Value, Text(refusal.Line)]),
        ConfidenceThresholdInvalidException refusal => (422, ConfidenceThresholdInvalidException.Reason, [refusal.Text]),
        ConfigurationNotEditableException => (422, ConfigurationNotEditableException.Reason, []),
        SettingNotEditableException refusal => (422, SettingNotEditableException.Reason, [refusal.Setting]),
        ConfigurationNotFoundException => (404, ConfigurationNotFoundException.Reason, []),

        // Traffic: candidates, contract and workflows from traffic (E2.3, E2.4, E3.1).
        TrafficCandidatesNotFoundException refusal => (404, TrafficCandidatesNotFoundException.Reason, [refusal.Api.DisplayName()]),
        ProposedFlowNotFoundException refusal => (404, "TrafficFlowNotFound", [refusal.Flow]),
        ProposedFlowBoundException refusal => (409, "TrafficFlowBound", [refusal.Flow, string.Join(", ", refusal.Apis.Select(api => api.DisplayName()))]),
        TrafficContractOutdatedException refusal => (409, "TrafficContractOutdated", [refusal.Flow]),
        TrafficContractEmptyException refusal => (409, "TrafficContractEmpty", [refusal.Flow]),
        CorrelationHeaderInvalidException => (400, CorrelationHeaderInvalidException.Reason, []),
        ScenarioWorkflowOutdatedException refusal => (409, "ScenarioWorkflowOutdated", [refusal.WorkflowId]),

        // The HAR import (E2.17, §11 Innocuité): never the file's content.
        HarFileMissingException => (400, HarFileMissingException.Reason, []),
        HarNotReadableException or RecordingNotReadableException => (400, "HarNotReadable", []),
        RecordingFieldRepeatedException refusal => (400, "HarFieldRepeated", [refusal.Field]),
        RecordingTooLargeException refusal => (413, refusal.Bound switch
        {
            RecordingBound.Entries => "HarTooManyEntries",
            RecordingBound.ValueCharacters => "HarValueTooLong",
            _ => "HarTooManyTokens",
        }, [Text(refusal.Limit)]),
        HarTooLargeException refusal => (413, HarTooLargeException.Reason, [Text(refusal.FileMebibytes), Text(refusal.InflatedMebibytes)]),

        // Field divergences and their follow-up (E2.10), path patterns (E2.12).
        DivergenceNotFoundException => (404, DivergenceNotFoundException.Reason, []),
        ContractDeparturesNotFoundException => (404, ContractDeparturesNotFoundException.Reason, []),
        ProposedDivergenceNotFoundException => (404, ProposedDivergenceNotFoundException.Reason, []),
        DivergenceChoiceUnknownException => (400, DivergenceChoiceUnknownException.Reason, []),
        DivergenceDecisionsFullException refusal => (409, DivergenceDecisionsFullException.Reason, [refusal.Limit]),
        MicrocksServiceNotFoundException refusal => (404, MicrocksServiceNotFoundException.Reason, [refusal.Api]),
        PathPatternNotFoundException refusal => (404, PathPatternNotFoundException.Reason, [refusal.Pattern]),
        PathPatternInvalidException refusal => (400, PathPatternInvalidException.Reason, [refusal.Text]),
        PathCorrectionInvalidException refusal => (400, PathCorrectionInvalidException.Reason, [refusal.Proposed, refusal.Corrected]),
        PathDecisionsFullException refusal => (409, PathDecisionsFullException.Reason, [refusal.Limit]),

        // Scenario files (E1.3, §11 Innocuité).
        TooManyScenarioFilesException refusal => (413, TooManyScenarioFilesException.Reason, [refusal.Most]),
        ScenarioFileTooLongException refusal => (413, ScenarioFileTooLongException.Reason, [refusal.Path, refusal.Longest]),
        ScenarioFileWithoutScenarioException refusal => (422, ScenarioFileWithoutScenarioException.Reason, [refusal.Path]),
        ScenarioFileMissingException => (400, ScenarioFileMissingException.Reason, []),
        ScenarioFileNotTextException refusal => (422, ScenarioFileNotTextException.Reason, [refusal.Path]),

        // Workflows from scenarios and the examples of an existing Arazzo (E3.3, E3.7, E3.8).
        ContractLinksOutdatedException refusal => (409, "ContractLinksOutdated", [refusal.Contract]),
        ArazzoFileMissingException => (400, ArazzoFileMissingException.Reason, []),
        _ => null,
    };

    private static string Teams(ApiOwner owner) => Names(owner.Teams);

    /// <summary>« api-facture (Lumen Bank, Nova Pay), api-devis (Lumen Bank) »: each API with the partners that would no longer read it.</summary>
    private static string LostText(IEnumerable<LostPartnerAccess> lost) =>
        string.Join(", ", lost.Select(one => $"{one.Api.Value} ({string.Join(", ", one.Partners.Select(partner => partner.Name))})"));

    private static string Names(IEnumerable<TeamSpaceId> spaces) => string.Join(", ", spaces.Select(space => space.Value));

    /// <summary>A day as the HTTP API writes it, <c>yyyy-MM-dd</c>.</summary>
    private static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}

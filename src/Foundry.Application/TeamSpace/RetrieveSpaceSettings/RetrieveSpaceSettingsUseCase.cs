using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="RetrieveSpaceSettingsQuery"/>: reads the team space's own <c>config.yaml</c> only (§11 Isolation), as
/// Foundry reads it at run time, and writes nothing. Absent, the defaults: <c>en</c> and 7 days (§11 Languages, §11
/// Données). A language that is not one, or a retention that is not a whole number of days from 1 to 30 (a quoted one
/// included: the reception keeps 7 days then), is given as written, marked not valid, so that it can be fixed. Every member of
/// the team space reads them, with whether they may change them (« Team context: Manage », A2.2).
/// </summary>
public sealed class RetrieveSpaceSettingsUseCase(ITeamFolderFilesGateway files, IUserAuthorization user)
{
    public async Task<SpaceSettingsViewModel> HandleAsync(RetrieveSpaceSettingsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var text = await files.ConfigurationTextOfAsync(query.TeamSpaceId, cancellationToken);
        var configured = text is null ? ConfiguredSettings.Unread() : await files.ReadConfigurationAsync(text, cancellationToken);
        var language = configured.Language ?? PullRequestLanguage.Configured(null).Code;
        var retention = configured.RetentionWritten ?? RetentionDays.Standard().Text();
        var retentionValid = configured.RetentionWritten is null
            || (configured.RetentionDays is { } days && WithinBounds(days));
        return new SpaceSettingsViewModel(language, Supported(language), retention, retentionValid,
            RetentionDays.Minimum(), RetentionDays.Maximum(),
            user.ManagesContextOf(query.TeamSpaceId));
    }

    internal static bool Supported(string language)
    {
        try
        {
            _ = new PullRequestLanguage(language);
            return true;
        }
        catch (PullRequestLanguageNotSupportedException)
        {
            return false;
        }
    }

    internal static bool WithinBounds(long days)
    {
        try
        {
            return new RetentionDays(days).Days == days;
        }
        catch (RetentionDaysInvalidException)
        {
            return false;
        }
    }
}

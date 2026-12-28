using System.Globalization;
using Foundry.Domain.SharedKernel;
using Microsoft.Net.Http.Headers;

namespace Foundry.Api.Shared;

/// <summary>
/// The version of a setting over HTTP (RFC 9110): its answers give it in <c>ETag</c>, and a change that names it in <c>If-Match</c> is
/// refused (412 <c>SettingChanged</c>) once the setting has another one. Without <c>If-Match</c>, or with <c>*</c>, the change is made.
/// </summary>
internal static class SettingTag
{
    private static readonly SettingVersion NoneOfOurs = new(-1);

    /// <summary>Gives this version with the answer.</summary>
    public static void Give(HttpContext context, SettingVersion version) =>
        context.Response.Headers.ETag = $"\"{version.Decisions.ToString(CultureInfo.InvariantCulture)}\"";

    /// <summary>The versions the author of a change read; none when they name none. A tag Foundry never gave is a version that never holds.</summary>
    public static IReadOnlyCollection<SettingVersion>? ReadBy(HttpRequest request)
    {
        var asked = request.Headers.IfMatch;
        if (asked.Count == 0)
        {
            return null;
        }

        if (!EntityTagHeaderValue.TryParseList(asked, out var tags))
        {
            throw new MalformedRequestException(HeaderNames.IfMatch);
        }

        return tags.Contains(EntityTagHeaderValue.Any) ? null : [.. tags.Select(VersionOf)];
    }

    private static SettingVersion VersionOf(EntityTagHeaderValue tag) =>
        !tag.IsWeak && int.TryParse(tag.Tag.AsSpan().Trim('"'), NumberStyles.None, CultureInfo.InvariantCulture, out var decisions) ? new SettingVersion(decisions) : NoneOfOurs;
}

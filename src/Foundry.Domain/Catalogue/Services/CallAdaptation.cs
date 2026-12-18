using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a breaking change does to the call of a verified example, before and after (FR-304, Q2): a member of the request
/// body or a query parameter added or now required, the call before without it and after with the example's value; one
/// removed, before with it and after without it; an operation removed, the call before and none after; any other change
/// leaves the call as it is, before and after. An example that does not hold what the change adds or removes does not
/// illustrate it.
/// </summary>
internal static class CallAdaptation
{
    private const string Request = "request";
    private const string Removed = "removed";
    private const string Operation = "operation";
    private static readonly string[] Shown = ["property", "required", "parameter"];

    /// <summary>The calls before and after of this change of this operation with this request; none when the request does not illustrate it.</summary>
    internal static CallPair? Adapt(OperationKey operation, OperationChange change, CallRequest request)
    {
        var (site, judgement) = change;
        var removed = judgement.Sign.Text == Removed;
        if (site.Facet.Kind.Text == Operation && removed)
        {
            return new CallPair(KiotaCalls.Written(operation, request), null);
        }

        var location = site.Place.Location;
        if (site.Place.Part.Text != Request || !Shown.Contains(site.Facet.Kind.Text) || !CallRequest.Shows(location))
        {
            return new CallPair(KiotaCalls.Written(operation, request), KiotaCalls.Written(operation, request));
        }

        if (!request.Holds(location))
        {
            return null;
        }

        var with = KiotaCalls.Written(operation, request);
        var without = KiotaCalls.Written(operation, request.Without(location));
        return removed ? new CallPair(with, without) : new CallPair(without, with);
    }
}

using System.Runtime.ExceptionServices;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Security;

/// <summary>
/// The rights the administrators decided (A2.2), the roles and the rights on single APIs, read once for a request, so that one given or withdrawn counts from the next
/// request on, on every replica; those in a team space archived give nothing until it is restored. Rights that could not be read fail the request that asks them, and it alone: the
/// Settings screen still says that the database of the state does not answer.
/// </summary>
internal sealed class RightsOfTheRequest
{
    /// <summary>The time the read may take: past it the rights are unread, so that a database that hangs does not hold every request.</summary>
    private static readonly TimeSpan LongestRead = TimeSpan.FromSeconds(5);

    private readonly InstanceRights? read;
    private readonly InstanceRights? whole;
    private readonly ExceptionDispatchInfo? failure;

    private RightsOfTheRequest(InstanceRights? whole, ArchivedSpaces archived, ExceptionDispatchInfo? failure)
    {
        this.whole = whole;
        read = whole?.Archiving(archived);
        this.failure = failure;
    }

    /// <summary>The rights in force for this request.</summary>
    public static InstanceRights Of(HttpContext request) => HeldBy(request).InForce(rights => rights.read!);

    /// <summary>The rights as if no team space were archived (A2.2): they open nothing, and only tell in which spaces archived the person had a role.</summary>
    public static InstanceRights WholeOf(HttpContext request) => HeldBy(request).InForce(rights => rights.whole!);

    /// <summary>Reads them for a signed-in request, before anything asks a right.</summary>
    public static async Task ReadAsync(HttpContext context, RequestDelegate next)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var (roles, onApis) = (context.RequestServices.GetRequiredService<IKeptRolesGateway>(), context.RequestServices.GetRequiredService<IKeptApiRightsGateway>());
            context.Features.Set(await ReadAsync(roles, onApis, context.RequestServices.GetRequiredService<IArchivedSpaces>(), context.RequestAborted));
        }

        await next(context);
    }

    /// <summary>These rights, already read, no team space being archived.</summary>
    public static RightsOfTheRequest Read(InstanceRights rights) => new(rights, ArchivedSpaces.None, null);

    private static async Task<RightsOfTheRequest> ReadAsync(IKeptRolesGateway roles, IKeptApiRightsGateway onApis, IArchivedSpaces archives, CancellationToken cancellationToken)
    {
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bounded.CancelAfter(LongestRead);
        try
        {
            return new RightsOfTheRequest(InstanceRights.Of(await roles.ReadAllAsync(bounded.Token), await onApis.ReadAllAsync(bounded.Token)), await archives.ReadAsync(bounded.Token), null);
        }
        catch (Exception unread) when (!cancellationToken.IsCancellationRequested)
        {
            return new RightsOfTheRequest(null, ArchivedSpaces.None, ExceptionDispatchInfo.Capture(unread));
        }
    }

    private static RightsOfTheRequest HeldBy(HttpContext request) =>
        request.Features.Get<RightsOfTheRequest>() ?? throw new InvalidOperationException("the rights in the team spaces were not read for this request");

    private InstanceRights InForce(Func<RightsOfTheRequest, InstanceRights> asked)
    {
        failure?.Throw();
        return asked(this);
    }
}

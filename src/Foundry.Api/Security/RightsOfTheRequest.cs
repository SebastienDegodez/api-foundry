using System.Runtime.ExceptionServices;
using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Api.Security;

/// <summary>
/// The rights the administrators decided (A2.2), the roles and the rights on single APIs, read once for a request, so that one given or withdrawn counts from the next
/// request on, on every replica. Rights that could not be read fail the request that asks them, and it alone: the
/// Settings screen still says that the database of the state does not answer.
/// </summary>
internal sealed class RightsOfTheRequest
{
    /// <summary>The time the read may take: past it the rights are unread, so that a database that hangs does not hold every request.</summary>
    private static readonly TimeSpan LongestRead = TimeSpan.FromSeconds(5);

    private readonly InstanceRights? read;
    private readonly ExceptionDispatchInfo? failure;

    private RightsOfTheRequest(InstanceRights? read, ExceptionDispatchInfo? failure)
    {
        this.read = read;
        this.failure = failure;
    }

    /// <summary>The rights in force for this request.</summary>
    public static InstanceRights Of(HttpContext request) =>
        (request.Features.Get<RightsOfTheRequest>() ?? throw new InvalidOperationException("the rights in the team spaces were not read for this request")).InForce();

    /// <summary>Reads them for a signed-in request, before anything asks a right.</summary>
    public static async Task ReadAsync(HttpContext context, RequestDelegate next)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var (roles, onApis) = (context.RequestServices.GetRequiredService<IKeptRolesGateway>(), context.RequestServices.GetRequiredService<IKeptApiRightsGateway>());
            context.Features.Set(await ReadAsync(roles, onApis, context.RequestAborted));
        }

        await next(context);
    }

    /// <summary>These rights, already read.</summary>
    public static RightsOfTheRequest Read(InstanceRights rights) => new(rights, null);

    private static async Task<RightsOfTheRequest> ReadAsync(IKeptRolesGateway roles, IKeptApiRightsGateway onApis, CancellationToken cancellationToken)
    {
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bounded.CancelAfter(LongestRead);
        try
        {
            return Read(InstanceRights.Of(await roles.ReadAllAsync(bounded.Token), await onApis.ReadAllAsync(bounded.Token)));
        }
        catch (Exception unread) when (!cancellationToken.IsCancellationRequested)
        {
            return new RightsOfTheRequest(null, ExceptionDispatchInfo.Capture(unread));
        }
    }

    private InstanceRights InForce()
    {
        failure?.Throw();
        return read!;
    }
}

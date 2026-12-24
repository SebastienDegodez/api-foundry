using System.Runtime.ExceptionServices;
using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Api.Security;

/// <summary>
/// The roles the administrators decided (A2.2), read once for a request, so that one given or withdrawn counts from the next
/// request on, on every replica. Roles that could not be read fail the request that asks them, and it alone: the
/// Settings screen still says that the database of the state does not answer.
/// </summary>
internal sealed class RolesOfTheRequest
{
    /// <summary>The time the read may take: past it the roles are unread, so that a database that hangs does not hold every request.</summary>
    private static readonly TimeSpan LongestRead = TimeSpan.FromSeconds(5);

    private readonly InstanceRoles? read;
    private readonly ExceptionDispatchInfo? failure;

    private RolesOfTheRequest(InstanceRoles? read, ExceptionDispatchInfo? failure)
    {
        this.read = read;
        this.failure = failure;
    }

    /// <summary>The roles in force for this request.</summary>
    public static InstanceRoles Of(HttpContext request) =>
        (request.Features.Get<RolesOfTheRequest>() ?? throw new InvalidOperationException("the roles of the team spaces were not read for this request")).InForce();

    /// <summary>Reads them for a signed-in request, before anything asks a right.</summary>
    public static async Task ReadAsync(HttpContext context, RequestDelegate next)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            context.Features.Set(await ReadAsync(context.RequestServices.GetRequiredService<IKeptRolesGateway>(), context.RequestAborted));
        }

        await next(context);
    }

    /// <summary>These roles, already read.</summary>
    public static RolesOfTheRequest Read(InstanceRoles roles) => new(roles, null);

    private static async Task<RolesOfTheRequest> ReadAsync(IKeptRolesGateway kept, CancellationToken cancellationToken)
    {
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bounded.CancelAfter(LongestRead);
        try
        {
            return Read(await kept.ReadAllAsync(bounded.Token));
        }
        catch (Exception unread) when (!cancellationToken.IsCancellationRequested)
        {
            return new RolesOfTheRequest(null, ExceptionDispatchInfo.Capture(unread));
        }
    }

    private InstanceRoles InForce()
    {
        failure?.Throw();
        return read!;
    }
}

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// Where the forge gateways tell what they leave behind (a branch they could not delete), as Java's <c>System.Logger</c>
/// of each gateway does; never a token.
/// </summary>
public interface IForgeLog
{
    void Info(string message);

    void Warn(string message);
}

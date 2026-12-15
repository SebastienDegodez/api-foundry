namespace Foundry.Infrastructure.Forges;

/// <summary>
/// Where the forge gateways tell what they leave behind (a branch they could not delete), as a log
/// line of each gateway; never a token.
/// </summary>
internal interface IForgeLog
{
    void Info(string message);

    void Warn(string message);
}

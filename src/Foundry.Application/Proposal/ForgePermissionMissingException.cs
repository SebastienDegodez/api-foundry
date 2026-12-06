namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: Foundry's identity on the forge lacks a right the delivery needs, named as the forge names it (the GitHub
/// App's <c>contents:write</c>, Azure DevOps' « Code (Read &amp; Write) »); nothing was written.
/// </summary>
public sealed class ForgePermissionMissingException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ForgePermissionMissing";

    public ForgePermissionMissingException(string permission)
        : base(Reason) => Permission = permission;

    /// <summary>The missing right, as the forge names it.</summary>
    public string Permission { get; }
}

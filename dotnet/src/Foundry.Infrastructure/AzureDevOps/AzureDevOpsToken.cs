using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// The identity Foundry acts as on Azure DevOps: a token read from a file mounted from an existing Kubernetes Secret (PRD
/// §11 Déploiement), either a personal access token, sent as <c>Basic</c> with an empty user name, or a service
/// principal's or managed identity's Microsoft Entra token, sent as <c>Bearer</c>. The file is read again at each
/// exchange, so a token rotated in the Secret is taken without a restart. A file that cannot be read or holds no token, or
/// an unknown kind, stops the start with a message naming the path or the kind only. The token never appears in
/// <see cref="ToString"/> nor in any message.
/// </summary>
public sealed class AzureDevOpsToken
{
    private readonly string file;
    private readonly Kind kind;

    private AzureDevOpsToken(string file, Kind kind)
    {
        this.file = file;
        this.kind = kind;
    }

    /// <summary>How a token of each kind is presented to Azure DevOps.</summary>
    private enum Kind
    {
        Pat,
        Bearer,
    }

    /// <summary>
    /// The token held by this file, of this kind (<c>pat</c> or <c>bearer</c>). <see cref="ArgumentException"/> when the
    /// kind is unknown or the file cannot be read or holds no token.
    /// </summary>
    public static AzureDevOpsToken FromFile(string file, string? kind)
    {
        var token = new AzureDevOpsToken(file, Named(kind));
        _ = token.Value() ?? throw new ArgumentException("The Azure DevOps token file cannot be read or holds no token: " + file);
        return token;
    }

    /// <summary>
    /// The <c>Authorization</c> header of an exchange, from the file as it is now; <see cref="AzureDevOpsUnreachableException"/>
    /// when the file can no longer be read or holds no token.
    /// </summary>
    internal string Authorization()
    {
        var value = Value() ?? throw new AzureDevOpsUnreachableException("the Azure DevOps token file holds no token");
        return kind == Kind.Pat ? "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(":" + value)) : "Bearer " + value;
    }

    /// <summary>Never the token.</summary>
    public override string ToString() => "AzureDevOpsToken[" + Name(kind) + ", ****]";

    private string? Value()
    {
        try
        {
            var text = PlainText.Strip(File.ReadAllText(file, new UTF8Encoding(false, true)));
            return text.Length == 0 ? null : text;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static string Name(Kind kind) => kind == Kind.Pat ? "pat" : "bearer";

    private static Kind Named(string? text) => text switch
    {
        "pat" => Kind.Pat,
        "bearer" => Kind.Bearer,
        _ => throw new ArgumentException("foundry.azure-devops.token-kind must be pat or bearer: " + (text ?? "null")),
    };
}

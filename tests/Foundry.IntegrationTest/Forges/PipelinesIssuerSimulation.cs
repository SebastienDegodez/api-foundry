namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The issuers of the pipelines of Azure DevOps simulated by the shared Microcks of the run (PRD §11 Tests): their description, what
/// chooses an answer and the answers, linked from tests/Resources (<c>azure-devops-pipelines-issuer/*.yaml</c>). The organisation asked for
/// chooses the answer.
/// </summary>
internal static class PipelinesIssuerSimulation
{
    /// <summary>The organisation whose issuer describes itself and publishes a key.</summary>
    public const string Contoso = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913";

    /// <summary>An organisation that has no issuer: 404.</summary>
    public const string Unknown = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b914";

    /// <summary>The organisation whose issuer sends whoever asks to another of its addresses, which describes it rightly.</summary>
    public const string Moved = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b915";

    /// <summary>The organisation whose issuer is out of order: 503.</summary>
    public const string Down = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b916";

    public static ForgeSimulation Simulation { get; } = new("azure-devops-pipelines-issuer", "1.0",
        "azure-devops-pipelines-issuer/pipelines-issuer.yaml", "azure-devops-pipelines-issuer/pipelines-issuer-metadata.yaml",
        "azure-devops-pipelines-issuer/pipelines-issuer-examples.yaml");
}

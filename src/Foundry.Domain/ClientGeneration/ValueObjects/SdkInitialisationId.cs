namespace Foundry.Domain.ClientGeneration;

/// <summary>The identifier of one initialisation of an SDK repository (EP-007), given by the entry point; the manifest keeps it.</summary>
public sealed record SdkInitialisationId(Guid Value)
{
    public string Text => Value.ToString("N");
}

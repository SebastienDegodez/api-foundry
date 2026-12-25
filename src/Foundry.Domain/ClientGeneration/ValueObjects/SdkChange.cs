namespace Foundry.Domain.ClientGeneration;

/// <summary>A classified change of the contract an SDK is generated again from, and whether its migration guide is published (EP-007).</summary>
public sealed record SdkChange(ClassifiedChange Change, bool Guided)
{
    public bool IsBreaking() => Change.What.Ruling.IsBreaking();
}

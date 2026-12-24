using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>The identifier of an import in the journal (EP-007): the pass that saw it, and the SDK it is for, so that a pass never keeps one twice.</summary>
public sealed record SdkContractImportId(PassId Pass, SdkTarget Target)
{
    public string Text => Pass.Value.ToString("N") + ":" + TextOf(Target);

    private static string TextOf(SdkTarget target) => target.Api.Value + ":" + target.Language.Value;
}

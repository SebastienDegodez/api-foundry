using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>The name of the Microcks service account a team space reads with (E1.1).</summary>
public sealed record ServiceAccount
{
    public ServiceAccount(string? name)
    {
        Name = PlainText.IsBlank(name) ? throw new MicrocksAddressInvalidException() : name;
    }

    public string Name { get; }
}

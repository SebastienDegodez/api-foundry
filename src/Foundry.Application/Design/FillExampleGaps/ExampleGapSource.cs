using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Where the contract whose gaps are filled comes from: the three generations that may use an AI engine (E1.1).</summary>
public abstract record ExampleGapSource
{
    private ExampleGapSource()
    {
    }

    /// <summary>A contract the team brings (an uploaded file).</summary>
    public sealed record Upload(ContractDocument Contract) : ExampleGapSource;

    /// <summary>An API Microcks imported.</summary>
    public sealed record ImportedApi(ApiIdentity Api) : ExampleGapSource;

    /// <summary>The contract a repository branch holds.</summary>
    public sealed record Repository(ContractLocation Location) : ExampleGapSource;
}

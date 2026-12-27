using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>SDK repositories read in part stay told so: an API absent from them may have one nobody could read.</summary>
public sealed class SdkRepositoriesReadInPartTests
{
    [Fact]
    public void Repositories_read_in_part_stay_so_without_those_of_some_APIs()
    {
        var read = new SdkRepositories([new SdkRepository(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp),
            new RepositoryName(Forge.GitHub, "payments-team/acme-payments-sdk-dotnet"))]);
        var others = new HashSet<ApiName> { new("acme-orders") };

        Assert.Equal((true, false), (read.Except(others).ReadWhole, read.ReadInPart().Except(others).ReadWhole));
    }
}

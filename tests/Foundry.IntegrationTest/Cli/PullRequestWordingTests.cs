using Foundry.Cli;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Cli;

/// <summary>The words the command line writes a pull request description with.</summary>
public sealed class PullRequestWordingTests
{
    // The checks of the delivery read the description: the file of dispatchers is said to replace the one of the repository.
    [Fact]
    public void A_file_of_dispatchers_is_said_to_replace_the_one_of_the_repository() =>
        Assert.StartsWith("replaces the file of the same name", new MessagesPullRequestWording().Replacing(Language.English), StringComparison.Ordinal);
}

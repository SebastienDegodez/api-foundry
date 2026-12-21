using Foundry.Domain.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The rule of the footprint of a repository (EP-004-S09 Q4) beyond the scenarios of hostile-contract-generation.feature:
/// the folder of the client is a folder, not a prefix of names, and the files touched are named in ordinal order.
/// </summary>
public sealed class RepositoryFootprintTests
{
    private const string Folder = "src/Generated/HostileApi";

    private static readonly string[] Touched = [".git/hooks/pre-commit", "README.md", "src/Generated/HostileApiV2/Evil.cs"];

    [Fact]
    public void Every_file_of_the_folder_of_the_client_may_change()
    {
        var before = Footprint(("src/Generated/HostileApi/HostileApiClient.cs", "1"), ("README.md", "1"));

        before.RequireUnchangedOutside(Footprint(("src/Generated/HostileApi/HostileApiClient.cs", "2"), ("src/Generated/HostileApi/kiota-lock.json", "1"), ("README.md", "1")), Folder);
    }

    [Fact]
    public void A_folder_whose_name_only_starts_with_the_one_of_the_client_is_outside_it_and_the_files_are_named_in_ordinal_order()
    {
        var before = Footprint(("README.md", "1"), ("src/Generated/HostileApi.cs", "1"));

        var refusal = Assert.Throws<ClientWrittenOutsideItsFolderException>(() => before.RequireUnchangedOutside(
            Footprint(("README.md", "2"), ("src/Generated/HostileApiV2/Evil.cs", "1"), ("src/Generated/HostileApi.cs", "1"), (".git/hooks/pre-commit", "1")), Folder));

        Assert.Equal(Folder, refusal.Folder);
        Assert.Equal(Touched, refusal.Files);
        Assert.Equal(ClientWrittenOutsideItsFolderException.Reason, refusal.Message);
    }

    private static RepositoryFootprint Footprint(params (string Path, string Mark)[] files) =>
        new(files.ToDictionary(file => file.Path, file => file.Mark, StringComparer.Ordinal));
}

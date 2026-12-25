using Foundry.Domain.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The rule of the footprint of a repository (EP-004-S09 Q4) beyond the scenarios of hostile-contract-generation.feature:
/// the folder of the client is a folder, not a prefix of names, and the files touched are named in ordinal order.
/// </summary>
public sealed class RepositoryFootprintTests
{
    private static readonly RepositoryPath Folder = new("src/Generated/HostileApi");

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
        Assert.Equal(Touched, refusal.Files.Select(file => file.Value));
        Assert.Equal(ClientWrittenOutsideItsFolderException.Reason, refusal.Message);
    }

    // On macOS and Windows, src/generated is the src/Generated of the .NET clients already there, and is listed under that name.
    [Fact]
    public void Where_the_case_of_a_path_does_not_matter_the_folder_of_the_client_is_the_one_already_there()
    {
        var folder = new RepositoryPath("src/generated/acme_payments");
        var before = Footprint(("src/Generated/AcmePayments/AcmePaymentsClient.cs", "1"));
        var after = Footprint(("src/Generated/AcmePayments/AcmePaymentsClient.cs", "1"), ("src/Generated/acme_payments/acme_payments_client.py", "1"));

        before.RequireUnchangedOutside(after, folder, StringComparison.OrdinalIgnoreCase);

        Assert.Throws<ClientWrittenOutsideItsFolderException>(() => before.RequireUnchangedOutside(after, folder));
    }

    [Fact]
    public void The_files_created_changed_or_removed_are_named_in_ordinal_order()
    {
        var before = Footprint(("b.cs", "1"), ("a.cs", "1"), ("same.cs", "1"));

        Assert.Equal(["a.cs", "b.cs", "obj/new.json"], before.ChangedIn(Footprint(("obj/new.json", "1"), ("same.cs", "1"), ("b.cs", "2"))).Select(file => file.Value));
        Assert.Empty(before.ChangedIn(before));
    }

    [Fact]
    public void A_path_is_in_a_folder_only_below_it()
    {
        Assert.True(new RepositoryPath("src/Generated/HostileApi/Models/Note.cs").IsIn(Folder));
        Assert.False(Folder.IsIn(Folder));
        Assert.False(new RepositoryPath("lib/src/Generated/HostileApi/Note.cs").IsIn(Folder));
    }

    [Fact]
    public void Nothing_is_missing_from_a_footprint()
    {
        Assert.Throws<ArgumentNullException>(() => new RepositoryPath(null!));
        Assert.Throws<ArgumentNullException>(() => new FileMark(null!));
        Assert.Throws<ArgumentNullException>(() => Folder.IsIn(null!));
        Assert.Throws<ArgumentNullException>(() => new RepositoryFootprint(null!));
        Assert.Throws<ArgumentNullException>(() => Footprint().RequireUnchangedOutside(null!, Folder));
        Assert.Throws<ArgumentNullException>(() => Footprint().RequireUnchangedOutside(Footprint(), null!));
    }

    private static RepositoryFootprint Footprint(params (string Path, string Mark)[] files) =>
        new(files.ToDictionary(file => new RepositoryPath(file.Path), file => new FileMark(file.Mark)));
}

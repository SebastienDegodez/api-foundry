using Foundry.Domain.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>The version of an SDK and what a regeneration raises of it (EP-007): <see cref="SdkVersion"/>, <see cref="SdkVersions"/>, <see cref="SdkChanges"/>, <see cref="SdkRelease"/>.</summary>
public sealed class SdkVersionTests
{
    [Theory]
    [InlineData("1.3.0", SdkBump.Major, "2.0.0")]
    [InlineData("1.3.2", SdkBump.Minor, "1.4.0")]
    [InlineData("1.3.2", SdkBump.Patch, "1.3.3")]
    [InlineData("0.4.1", SdkBump.Major, "1.0.0")]
    [InlineData("1.3", SdkBump.Minor, "1.4.0")]
    [InlineData(" 2 ", SdkBump.Patch, "2.0.1")]
    [InlineData("1.3.0+sha.1", SdkBump.Patch, "1.3.1")]
    [InlineData("2.0.0-beta.1", SdkBump.Major, "2.0.0")]
    [InlineData("2.0.0-beta.1", SdkBump.Minor, "2.0.0")]
    [InlineData("1.4.0-rc", SdkBump.Major, "2.0.0")]
    [InlineData("1.4.2-rc", SdkBump.Minor, "1.5.0")]
    [InlineData("1.4.2-rc", SdkBump.Patch, "1.4.2")]
    public void A_version_is_raised_by_its_number(string stated, SdkBump bump, string next) => Assert.Equal(next, SdkVersion.Of(stated)?.Raised(bump).Value);

    [Theory]
    [InlineData("")]
    [InlineData("1.2.3.4")]
    [InlineData("$(ReleaseVersion)")]
    [InlineData("v1.0.0")]
    [InlineData("1.0.0-")]
    [InlineData("1.9999999999.0")]
    public void Any_other_text_is_no_version(string text) => Assert.Null(SdkVersion.Of(text));

    [Theory]
    [InlineData("1.4.0", "1.10.0", true)]
    [InlineData("1.4.0", "1.4.0", false)]
    [InlineData("2.0.0", "1.9.9", false)]
    public void Versions_are_ordered_by_their_numbers(string one, string other, bool below) => Assert.Equal(below, SdkVersion.Of(one)!.IsBelow(SdkVersion.Of(other)!));

    // The team's choice is kept, unless the changes call for more.
    [Theory]
    [InlineData(null, "1.4.0")]
    [InlineData("1.4.1", "1.4.1")]
    [InlineData("1.4.0-rc.1", "1.4.0-rc.1")]
    [InlineData("1.3.9", "1.4.0")]
    public void The_version_the_team_chose_is_kept_unless_it_is_below(string? chosen, string next) =>
        Assert.Equal(next, new SdkVersions(SdkVersion.Of("1.3.0"), chosen is null ? null : new SdkChosenVersion(SdkVersion.Of(chosen)!, ForThisContract: false)).Next(SdkBump.Minor)?.Value);

    // On the contract the team read, its choice stands below the version deduced, never below the main branch.
    [Theory]
    [InlineData("1.3.1", "1.3.1")]
    [InlineData("1.3.0", "1.3.0")]
    [InlineData("1.2.9", "1.4.0")]
    public void The_version_the_team_chose_for_this_contract_is_kept(string chosen, string next) =>
        Assert.Equal(next, new SdkVersions(SdkVersion.Of("1.3.0"), new SdkChosenVersion(SdkVersion.Of(chosen)!, ForThisContract: true)).Next(SdkBump.Minor)?.Value);

    [Fact]
    public void A_version_the_team_manages_is_never_deduced()
    {
        var release = new SdkRelease(new SdkVersions(null), SdkChanges.Unclassified);

        Assert.Equal((null, null, null, SdkBump.Major), (release.Previous, release.Deduced, release.Next, release.Bump));
    }

    [Theory]
    [InlineData("breaking", SdkBump.Major)]
    [InlineData("risky", SdkBump.Minor)]
    [InlineData("compatible", SdkBump.Minor)]
    public void The_worst_change_says_which_number_to_raise(string verdict, SdkBump bump)
    {
        Assert.Equal(bump, SdkChanges.Of([Change("compatible"), Change(verdict)]).Bump());
        Assert.Equal(SdkBump.Patch, SdkChanges.Of([]).Bump());
    }

    private static SdkChange Change(string verdict) => new(
        new ClassifiedChange(new ChangedPlace(new MigratedOperation("refunds.list", OperationAddress.Of("GET /refunds")), new ChangedPart("200", ["body"])),
            new ClassifiedFact(new ChangedFact("property", string.Empty), new ChangeRuling("added", verdict))), Guided: false);
}

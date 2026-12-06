using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>The team spaces an AI provider serves (E4.5, §11 Isolation). Port of EnabledSpacesTest.java.</summary>
public sealed class EnabledSpacesTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    [Fact]
    public void EverySpaceAdmitsEveryTeamSpace()
    {
        Assert.True(EnabledSpaces.Every().Admits(Payments));
        Assert.True(EnabledSpaces.Every().Admits(Claims));
        Assert.True(EnabledSpaces.Every().IsEvery());
        Assert.Empty(EnabledSpaces.Every().Named);
    }

    [Fact]
    public void NamedSpacesAdmitOnlyThemselves()
    {
        var paymentsOnly = EnabledSpaces.Only([Payments]);
        Assert.True(paymentsOnly.Admits(Payments));
        Assert.False(paymentsOnly.Admits(Claims));
        Assert.False(paymentsOnly.IsEvery());
        Assert.Equal([Payments], paymentsOnly.Named);
        Assert.False(EnabledSpaces.Only([]).Admits(Payments));
    }

    [Fact]
    public void TwoEnablingsOfTheSameSpacesAreEqual()
    {
        Assert.Equal(EnabledSpaces.Only([Payments]), EnabledSpaces.Only([Payments]));
        Assert.Equal(EnabledSpaces.Only([Payments]).GetHashCode(), EnabledSpaces.Only([Payments]).GetHashCode());
        Assert.Equal(EnabledSpaces.Every(), EnabledSpaces.Every());
        Assert.NotEqual(EnabledSpaces.Only([Claims]).GetHashCode(), EnabledSpaces.Only([Payments]).GetHashCode());
        Assert.NotEqual(EnabledSpaces.Every(), EnabledSpaces.Only([Payments]));
        Assert.NotEqual(EnabledSpaces.Only([Claims]), EnabledSpaces.Only([Payments]));
        Assert.False(EnabledSpaces.Every().Equals("*"));
    }
}

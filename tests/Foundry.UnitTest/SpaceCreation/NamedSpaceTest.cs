using Foundry.Domain.Access;

namespace Foundry.UnitTest.SpaceCreation;

/// <summary><see cref="NamedSpace"/>: an identifier longer than 63 characters is not created, though a space born with one is still named (A2.2).</summary>
public sealed class NamedSpaceTest
{
    [Fact]
    public void An_identifier_created_has_at_most_63_characters()
    {
        var longest = NamedSpace.Typed(new string('p', 63), "Paiements");
        var tooLong = NamedSpace.Typed(new string('p', 64), "Paiements");

        Assert.Same(longest, longest.Creatable([]));
        Assert.Throws<SpaceIdentifierUnreadableException>(() => tooLong.Creatable([]));
    }
}

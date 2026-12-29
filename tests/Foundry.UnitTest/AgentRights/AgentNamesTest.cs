using Foundry.Domain.Access;

namespace Foundry.UnitTest.AgentRights;

/// <summary>How the program of an agent is named (A6.5), and what of a text of the front is no agent.</summary>
public sealed class AgentNamesTest
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void A_token_that_names_no_client_leaves_one_agent_to_its_person(string? id)
    {
        Assert.Same(AgentClient.Unnamed, AgentClient.Named(id));
        Assert.Equal("-", AgentClient.Unnamed.Id);
    }

    [Theory]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public void A_name_is_kept_whole_up_to_200_characters(int length, bool kept) =>
        Assert.Equal(kept ? new string('a', length) : null, AgentClient.Named(new string('a', length))?.Id);

    [Fact]
    public void A_name_that_holds_a_control_character_names_no_client() => Assert.Null(AgentClient.Named("claude\ncode"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("key")]
    [InlineData(".Y2xhdWRl")]
    [InlineData("key.")]
    [InlineData("key.Y2xhdWRl.more")]
    [InlineData("key.not base64!")]
    [InlineData("key.Y2xhdWRlCg")]
    public void A_text_that_names_no_agent_is_none(string? text) => Assert.Null(AgentReference.Read(text));

    [Fact]
    public void An_agent_is_read_back_from_the_text_that_names_it() =>
        Assert.Equal("claude", AgentReference.Read("key.Y2xhdWRl")?.Client.Id);
}

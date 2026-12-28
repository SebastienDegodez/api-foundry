using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>The version of a <c>pyproject.toml</c>: read and replaced in <c>[project]</c> alone, every other character kept; the team's when stated any other way.</summary>
public sealed class PyprojectVersionTests
{
    [Theory]
    [InlineData("[project]\nname = \"a\"\nversion = \"1.2.3\" # ours\n", "[project]\nname = \"a\"\nversion = \"2.0.0\" # ours\n")]
    [InlineData("[tool.x]\nversion = \"9.9.9\"\n\n[project] # it\r\nversion='1.2.3'\r\ndependencies = [\r\n    \"b\",\r\n]\r\n[tool.y]\r\nversion = \"8.8.8\"", "[tool.x]\nversion = \"9.9.9\"\n\n[project] # it\r\nversion='2.0.0'\r\ndependencies = [\r\n    \"b\",\r\n]\r\n[tool.y]\r\nversion = \"8.8.8\"")]
    [InlineData("  [project]\n  version = \"1.2.3\"\n  [tool.y]\n  version = \"8.8.8\"\n", "  [project]\n  version = \"2.0.0\"\n  [tool.y]\n  version = \"8.8.8\"\n")]
    public void The_version_of_the_project_alone_is_replaced(string before, string after)
    {
        var version = PyprojectVersion.Of(before);

        Assert.Equal("1.2.3", version?.Stated?.Value);
        Assert.Equal(after, version!.With(SdkVersion.Of("2.0.0")!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("[project]\nname = \"a\"\ndynamic = [\"version\"]\n")]
    [InlineData("[project]\nname = \"a\"\n[tool.poetry]\nversion = \"1.2.3\"\n")]
    [InlineData("[project]\nversion = \"1.0.0b1\"\n")]
    [InlineData("[project]\n# version = \"1.2.3\"\n")]
    [InlineData("[project]\nversion = \"1.2.3\"\nversion = \"1.2.4\"\n")]
    [InlineData("[project]\nname = \"a\"\n  [tool.y]\n  version = \"1.2.3\"\n")]
    [InlineData("[project]\ndynamic = [\"readme\",\n  'version']\nversion = \"1.2.3\"\n")]
    [InlineData("[tool.x]\ntext = \"\"\"\n[project]\nversion = \"1.2.3\"\n\"\"\"\n")]
    [InlineData("[tool.x]\ntext = '''\n[project]\nversion = \"1.2.3\"\n'''\n")]
    public void A_version_stated_any_other_way_is_the_team_s(string project) => Assert.Null(PyprojectVersion.Of(project));
}

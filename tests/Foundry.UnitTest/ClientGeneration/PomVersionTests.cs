using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>The version of a <c>pom.xml</c>: the one of the project itself is read and replaced, every other character kept; the team's when stated any other way.</summary>
public sealed class PomVersionTests
{
    private const string Dependency = "<dependencies><dependency><version>1.2.3</version></dependency></dependencies>";

    [Theory]
    [InlineData("<project>" + Dependency + "<version>1.2.3</version></project>", "<project>" + Dependency + "<version>2.0.0</version></project>")]
    [InlineData("<project xmlns=\"http://maven.apache.org/POM/4.0.0\">\r\n  <parent><version>1.2.3</version></parent>\r\n  <version>\r\n    1.2.3\r\n  </version> <!-- 1.2.3 -->\r\n</project>\r\n",
        "<project xmlns=\"http://maven.apache.org/POM/4.0.0\">\r\n  <parent><version>1.2.3</version></parent>\r\n  <version>\r\n    2.0.0\r\n  </version> <!-- 1.2.3 -->\r\n</project>\r\n")]
    public void The_version_of_the_project_alone_is_replaced(string before, string after)
    {
        var version = PomVersion.Of(before);

        Assert.Equal("1.2.3", version?.Stated?.Value);
        Assert.Equal(after, version!.With(SdkVersion.Of("2.0.0")!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("<project>")]
    [InlineData("<project/>")]
    [InlineData("<project><parent><version>1.2.3</version></parent></project>")]
    [InlineData("<project><version>${revision}</version><properties><revision>1.2.3</revision></properties></project>")]
    [InlineData("<project><version>1.0.RELEASE</version></project>")]
    [InlineData("<project><version/></project>")]
    [InlineData("<project><version><![CDATA[1.2.3]]></version></project>")]
    [InlineData("<project><version>1.2.3<!-- ours --></version></project>")]
    [InlineData("<project><version>1.2.3</version><version>1.2.4</version></project>")]
    [InlineData("<!DOCTYPE project [<!ENTITY v \"1.2.3\">]><project><version>&v;</version></project>")]
    public void A_version_stated_any_other_way_is_the_team_s(string project) => Assert.Null(PomVersion.Of(project));
}

using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>The version in the text of a project (EP-007): <see cref="SdkProjectVersion"/>.</summary>
public sealed class SdkProjectVersionTests
{
    private static readonly SdkVersion Next = SdkVersion.Of("1.4.0")!;

    [Theory]
    [InlineData("<Project>\n  <PropertyGroup>\n    <Version>1.3.0</Version>\n  </PropertyGroup>\n</Project>", "<Project>\n  <PropertyGroup>\n    <Version>1.4.0</Version>\n  </PropertyGroup>\n</Project>")]
    [InlineData("<Project>\r\n<!-- <Version>9</Version> -->\r\n<PropertyGroup><A>é</A><Version>\r\n 1.3.0 </Version></PropertyGroup></Project>", "<Project>\r\n<!-- <Version>9</Version> -->\r\n<PropertyGroup><A>é</A><Version>\r\n 1.4.0 </Version></PropertyGroup></Project>")]
    [InlineData("<Project>\n<ItemGroup><PackageReference Include=\"x\"><Version>9.0.0</Version></PackageReference></ItemGroup><PropertyGroup><Version>1.3.0</Version></PropertyGroup></Project>", "<Project>\n<ItemGroup><PackageReference Include=\"x\"><Version>9.0.0</Version></PackageReference></ItemGroup><PropertyGroup><Version>1.4.0</Version></PropertyGroup></Project>")]
    [InlineData("<Project>\n<PropertyGroup><version>1.3.0</version></PropertyGroup></Project>", "<Project>\n<PropertyGroup><version>1.4.0</version></PropertyGroup></Project>")]
    [InlineData("<Project><Import Project=\"x.targets\" /><PropertyGroup><Version>1.3.0</Version></PropertyGroup></Project>", "<Project><Import Project=\"x.targets\" /><PropertyGroup><Version>1.4.0</Version></PropertyGroup></Project>")]
    public void Only_the_version_is_replaced(string project, string written)
    {
        var version = SdkProjectVersion.Of(project)!;

        Assert.Equal("1.3.0", version.Stated?.Value);
        Assert.Equal(written, version.With(Next));
    }

    [Theory]
    [InlineData("<Project>\n  <PropertyGroup>\n    <A>1</A>\n  </PropertyGroup>\n</Project>", "<Project>\n  <PropertyGroup>\n    <Version>1.4.0</Version>\n    <A>1</A>\n  </PropertyGroup>\n</Project>")]
    [InlineData("<Project>\r\n\t<PropertyGroup Condition=\"x\"><B/></PropertyGroup>\r\n\t<PropertyGroup>\r\n\t\t<A>1</A></PropertyGroup></Project>", "<Project>\r\n\t<PropertyGroup Condition=\"x\"><B/></PropertyGroup>\r\n\t<PropertyGroup>\r\n\t\t<Version>1.4.0</Version>\r\n\t\t<A>1</A></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup><A>1</A></PropertyGroup></Project>", "<Project><PropertyGroup><Version>1.4.0</Version><A>1</A></PropertyGroup></Project>")]
    public void A_project_without_a_version_gets_one_before_its_first_property(string project, string written)
    {
        var version = SdkProjectVersion.Of(project)!;

        Assert.Null(version.Stated);
        Assert.Equal(written, version.With(Next));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a project")]
    [InlineData("<Project />")]
    [InlineData("<!DOCTYPE p [<!ENTITY v \"1.0.0\">]><Project><PropertyGroup><Version>&v;</Version></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup><Version>$(V)</Version></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup><Version /></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup><Version>1.0.0<!-- x --></Version></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup><Version><![CDATA[1.0.0]]></Version></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup><Version Condition=\"x\">1.0.0</Version></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup Condition=\"x\"><Version>1.0.0</Version></PropertyGroup></Project>")]
    [InlineData("<Project><Target><PropertyGroup><Version>1.0.0</Version></PropertyGroup></Target></Project>")]
    [InlineData("<Project><PropertyGroup><Version>1.0.0</Version><Version>1.1.0</Version></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup><VersionPrefix>1.0.0</VersionPrefix></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup><Version>1.0.0</Version><PackageVersion>2.0.0</PackageVersion></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup><versionprefix>1.0.0</versionprefix></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup><A>1</A></PropertyGroup><Import Project=\"version.props\" /></Project>")]
    [InlineData("<Project><PropertyGroup><A>1</A></PropertyGroup><ItemGroup><PackageReference Include=\"MinVer\" /></ItemGroup></Project>")]
    [InlineData("<Project><PropertyGroup><Version>1.0.0</Version></PropertyGroup><ItemGroup><PackageReference Include=\"minver\" /></ItemGroup></Project>")]
    [InlineData("<Project><PropertyGroup><A>1</A></PropertyGroup><ItemGroup><PackageReference Include=\"Nerdbank.GitVersioning\" /></ItemGroup></Project>")]
    [InlineData("<Project><PropertyGroup><A>1</A></PropertyGroup><ItemGroup><PackageReference Include=\"GitVersion.MsBuild\" /></ItemGroup></Project>")]
    public void A_version_stated_any_other_way_is_the_teams(string project) => Assert.Null(SdkProjectVersion.Of(project));
}

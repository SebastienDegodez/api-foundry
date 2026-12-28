using Foundry.Domain.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>The languages of an SDK repository as the scenarios name them.</summary>
internal static class SdkLanguages
{
    public static ClientLanguage Named(string language) => language == ".NET" ? ClientLanguage.CSharp : ClientLanguage.Of(language);
}

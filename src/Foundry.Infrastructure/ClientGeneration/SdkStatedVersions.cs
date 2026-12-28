using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>The version the file of a project states (EP-007), and where in its text.</summary>
internal interface ISdkStatedVersion
{
    /// <summary>The version it states; none when it states none, and may.</summary>
    SdkVersion? Stated { get; }

    /// <summary>The text of the file once it states this version, every other character kept.</summary>
    string With(SdkVersion version);
}

/// <summary>The version of a project, read as its language states it.</summary>
internal static class SdkStatedVersions
{
    /// <summary>The version this file of the project states; none when the team manages it, or when the text is no such file.</summary>
    public static ISdkStatedVersion? Of(SdkProject project, string text) => project.Language.Stack switch
    {
        "python" => PyprojectVersion.Of(text),
        "java" => PomVersion.Of(text),
        _ => SdkProjectVersion.Of(text),
    };
}

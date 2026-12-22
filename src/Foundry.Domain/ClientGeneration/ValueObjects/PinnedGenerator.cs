namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client generator Foundry pins (FR-401, EP-004-S02 Q4): Kiota at one version, whose official binary must be found in
/// the PATH of the person's machine at that very version before anything is written. None found, or another version, is
/// refused with <see cref="ClientGeneratorMissingException"/>, which names the version expected.
/// </summary>
public sealed record PinnedGenerator(GeneratorVersion Version)
{
    /// <summary>The name of the generator Foundry pins, as the « SDK » tab and the manifest of an SDK repository name it.</summary>
    public const string Name = "Kiota";

    /// <summary>Accepts the generator installed when it is the pinned version; refuses none or another one.</summary>
    public void Require(GeneratorVersion? installed)
    {
        if (installed != Version)
        {
            throw new ClientGeneratorMissingException(Version, installed);
        }
    }
}

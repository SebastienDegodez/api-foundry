namespace Foundry.Domain.SharedKernel;

/// <summary>Refusal: the setting changed since the author of this change read it (<see cref="SettingVersion"/>). They read it again, then decide.</summary>
public sealed class SettingChangedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SettingChanged";
}

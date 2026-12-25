namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Which number of the version of an SDK a regeneration raises (EP-007), by the changes of its contract: the major one for a
/// change that breaks a consumer, the minor one for any other classified change, the patch when none is. Its value is the
/// position of the number raised, from 0 for the major one.
/// </summary>
public enum SdkBump
{
    Major = 0,
    Minor = 1,
    Patch = 2,
}

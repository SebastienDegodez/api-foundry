namespace Foundry.Domain.Contract;

/// <summary>
/// Which number of a contract's version a change calls to raise (E1.14): the major one for a breaking change, the minor
/// one for a compatible or risky one, the patch for an unchanged shape. Its value is the position of the number raised,
/// from 0 for the major one.
/// </summary>
public enum VersionBump
{
    Major = 0,
    Minor = 1,
    Patch = 2,
}

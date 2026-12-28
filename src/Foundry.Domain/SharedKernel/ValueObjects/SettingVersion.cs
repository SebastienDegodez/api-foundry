namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The state of a setting whose journal is only ever added to: the number of decisions that led there. A change may name the versions its
/// author read; decided on another one, it would undo a decision they never saw.
/// </summary>
public sealed record SettingVersion(int Decisions)
{
    /// <summary>Refuses a change whose author read other versions than this one; an author who names none is not asked.</summary>
    /// <exception cref="SettingChangedException">The setting changed since it was read.</exception>
    public void RequireAmong(IReadOnlyCollection<SettingVersion>? read)
    {
        if (read is not null && !read.Contains(this))
        {
            throw new SettingChangedException();
        }
    }
}

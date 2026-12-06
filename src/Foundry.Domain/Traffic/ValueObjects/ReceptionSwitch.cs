namespace Foundry.Domain.Traffic;

/// <summary>
/// Whether a team space receives traffic (E2.5): switched off, it receives nothing, and the application it observes goes
/// on as before; on unless its team switched it off.
/// </summary>
public enum ReceptionSwitch
{
    On,
    Off,
}

/// <summary>What a <see cref="ReceptionSwitch"/> lets through.</summary>
public static class ReceptionSwitchExtensions
{
    public static bool Receives(this ReceptionSwitch reception) => reception == ReceptionSwitch.On;
}

namespace Foundry.Domain.Design;

/// <summary>
/// Port: where the generators' draws come from. An adapter gives, for a key, a sequence of draws that depends on that key
/// only, so that the same seed gives the same values and fields do not share their draws (§11 Reproductibilité). The
/// domain never draws from a clock nor from a platform random.
/// </summary>
public interface IDrawSource
{
    IDraws DrawsFor(DrawKey key);
}

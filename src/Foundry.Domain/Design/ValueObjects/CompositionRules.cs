using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// How the values of a composite field are put together (E1.8, E1.16): the examples mode, which says whether an object takes
/// its required properties only, and the values a required property takes when no rank of PRD §9 gives one
/// (<see cref="RequiredValues"/>).
/// </summary>
internal sealed record CompositionRules(ExamplesMode Mode, RequiredValues Required)
{
    internal bool RequiredOnly() => Mode == ExamplesMode.RequiredOnly;
}

using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Command: a call comes with a personal token (NFR-A04); nobody is recognised yet, so it carries the pass of the entry point that takes it.</summary>
public sealed record CountTokenCallCommand(PassId Pass, TokenCall Call);

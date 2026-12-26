using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: this person uses the web page, their identity read at its last sign-in or renewal (A6.1).</summary>
public sealed record RefreshPersonReadingCommand(PersonId Person);

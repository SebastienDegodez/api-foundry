using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The person who signed in to the web page, as their identity states them: the only one who creates and lists personal tokens (A6.1), and asks to join
/// a team space or answers who asks (A2.10, A2.11).</summary>
public interface IPersonSignedIn
{
    /// <summary>
    /// Who they are and when their identity was read; none for a call made with a personal token, by an agent or by a partner, nor for an
    /// identity that does not say who it is or when it was read.
    /// </summary>
    PersonReading? Read();
}

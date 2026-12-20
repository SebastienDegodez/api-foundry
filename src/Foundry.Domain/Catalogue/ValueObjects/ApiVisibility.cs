namespace Foundry.Domain.Catalogue;

/// <summary>
/// Who may read an API (A5.2, A5.3): <see cref="Internal"/>, every signed-in person of the company, the level of an
/// API no decision changed; <see cref="Public"/>, everyone, without signing in, person or agent; <see cref="Private"/>, its
/// owner team alone. Opening an API to chosen partners is another dimension, not a level.
/// </summary>
public enum ApiVisibility
{
    Internal,
    Public,
    Private,
}

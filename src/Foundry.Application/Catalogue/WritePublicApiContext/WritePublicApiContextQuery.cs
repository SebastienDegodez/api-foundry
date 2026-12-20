using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the Markdown of a public API for an agent that is not signed in (A5.2, AC-02), written in a language.</summary>
public sealed record WritePublicApiContextQuery(PublicApiContextViewModel Context, Language Language);

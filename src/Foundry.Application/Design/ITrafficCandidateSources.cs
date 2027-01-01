namespace Foundry.Application.Design;

/// <summary>Port: what the candidates of a team space are read from (E2.3), whatever the kind of its APIs. Gives each side, owns no rule.</summary>
public interface ITrafficCandidateSources
{
    ITrafficDesignSources Rest { get; }

    IGraphQlTrafficSources GraphQl { get; }
}

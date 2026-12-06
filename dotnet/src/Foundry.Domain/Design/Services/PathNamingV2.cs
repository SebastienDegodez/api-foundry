using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// <c>path.naming v2</c> (E2.8, PRD §8): the pattern of each observed path, its variable part named after the contract, else
/// the team's dictionary, else the word before it, never generically. A path a contract template fits takes that template;
/// the other paths of one shape (their variable segments, those holding a digit and not a version, set aside) share one
/// pattern; so do paths otherwise alike whose word at one place, never the last, takes at least three distinct words
/// (<see cref="NamePlaces"/>). Pure and deterministic.
/// </summary>
public sealed class PathNamingV2
{
    public static readonly AlgorithmReference Reference = new("path.naming", 2);

    private readonly ContractPathTemplates templates;
    private readonly NamingDictionaries dictionaries;

    public PathNamingV2(ContractPathTemplates templates, NamingDictionaries dictionaries)
    {
        this.templates = templates;
        this.dictionaries = dictionaries;
    }

    /// <summary>The pattern proposed for each of these paths.</summary>
    internal Func<ObservedPath, PathPattern> Proposals(ObservedPaths paths)
    {
        var unnamed = paths.Stream().Where(path => templates.Fitting(path) is null).Select(path => path.Segments()).ToList();
        var places = NamePlaces.Of(unnamed);
        var shapes = unnamed
            .GroupBy(places.Shape)
            .ToDictionary(shape => shape.Key, shape => new SimilarPaths(shape, places).Named(dictionaries));
        return path => templates.Fitting(path) ?? shapes[places.Shape(path.Segments())];
    }
}

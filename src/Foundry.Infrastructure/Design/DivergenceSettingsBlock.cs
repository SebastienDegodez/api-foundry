using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.TeamContext;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The block <c>divergences</c> of a team's <c>config.yaml</c> (E2.6, E2.10, E2.13, PRD §10): <c>mode</c> (the team's
/// mode), <c>update</c> (what an update to the traffic adds), <c>rules</c> (a treatment per rule, at most
/// <see cref="Rules"/>) and <c>apis</c> (a mode per API, at most <see cref="Overrides"/>, the first one of an API kept).
/// Anything missing, or set to a value Foundry does not know, reads as its default.
/// </summary>
internal static class DivergenceSettingsBlock
{
    internal const int Overrides = 100;
    internal const int Rules = 64;

    public static DivergenceHandling Read(YamlNode? configuration)
    {
        var block = configuration.Field("divergences");
        var team = Text(block.Field("mode")) is { } mode && DivergenceModeExtensions.Named(mode) is { } named
            ? named
            : DivergenceMode.AlertPullRequestOnDemand;
        var update = Text(block.Field("update")) is { } updating && ContractUpdateModeExtensions.Named(updating) is { } chosen
            ? chosen
            : ContractUpdateMode.DocumentedOnly;
        return new DivergenceHandling(
            new DivergenceModes(team, ApiModes(block.Field("apis"))),
            new DivergencePolicy(new RuleTreatments(Treatments(block.Field("rules"))), update));
    }

    private static Dictionary<DivergenceRule, RuleTreatment> Treatments(YamlNode? rules)
    {
        var treatments = new Dictionary<DivergenceRule, RuleTreatment>();
        if (rules is not YamlMappingNode mapping)
        {
            return treatments;
        }

        foreach (var (key, value) in mapping.Children.Take(Rules))
        {
            if (Rule(key) is { } rule && Text(value) is { } text && RuleTreatmentExtensions.Named(text) is { } treatment)
            {
                treatments[rule] = treatment;
            }
        }

        return treatments;
    }

    private static Dictionary<ApiIdentity, DivergenceMode> ApiModes(YamlNode? apis)
    {
        var overrides = new Dictionary<ApiIdentity, DivergenceMode>();
        if (apis is not YamlSequenceNode sequence)
        {
            return overrides;
        }

        foreach (var api in sequence.Children.Take(Overrides))
        {
            if (Identity(api) is { } identity && Text(api.Field("mode")) is { } text && DivergenceModeExtensions.Named(text) is { } mode)
            {
                overrides.TryAdd(identity, mode);
            }
        }

        return overrides;
    }

    private static ApiIdentity? Identity(YamlNode api) =>
        Text(api.Field("api")) is { } name && Text(api.Field("version")) is { } version ? ApiIdentity.Of(name, version) : null;

    private static DivergenceRule? Rule(YamlNode key) =>
        key.ScalarText() is { } identifier ? DivergenceRule.Values.FirstOrDefault(rule => rule.Identifier() == identifier) : null;

    /// <summary>The trimmed text of a scalar; none for a collection, a null or a blank value.</summary>
    private static string? Text(YamlNode? node) => node.ScalarText()?.Trim() is { Length: > 0 } text ? text : null;
}

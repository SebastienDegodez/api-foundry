using System.Reflection;
using Foundry.Domain.ClientGeneration;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The parts of the integration tests leave out every proof of Kiota (<c>Category=KiotaProof</c>, <c>Category=KiotaHostileProof</c>,
/// test-part.sh) and the job « Kiota proof » runs those of one language (<c>Proves=python</c>): a proof that names no language
/// delivered would run nowhere, and its silence would read as a success. A client that is only compiled
/// (<c>Category=KiotaClient</c>, job « Kiota clients », <c>Compiles=go</c>) is no proof: each language delivered has one or the other.
/// </summary>
public sealed class KiotaProofTraitsTests
{
    [Fact]
    public void Every_proof_of_Kiota_names_the_language_whose_job_runs_it() =>
        Assert.Empty(RunNowhere(typeof(KiotaProofTraitsTests).Assembly.GetTypes().Where(type => type.DeclaringType != typeof(KiotaProofTraitsTests))));

    // The rule can fail: a proof without a language, or with an empty one, on its class or on one of its tests.
    [Fact]
    public void A_proof_of_Kiota_without_a_language_delivered_is_named() =>
        Assert.Equal(
            [nameof(WithoutLanguage), nameof(WithAnEmptyLanguage), nameof(OnOneTest) + "." + nameof(OnOneTest.Proof)],
            RunNowhere([typeof(WithoutLanguage), typeof(WithAnEmptyLanguage), typeof(OnOneTest), typeof(InPython)]));

    [Fact]
    public void Each_language_delivered_is_proved_or_at_least_compiled() =>
        Assert.Equal(ClientLanguage.Delivered.Select(language => language.Value).Order(StringComparer.Ordinal),
            typeof(KiotaProofTraitsTests).Assembly.GetTypes().Where(type => type.DeclaringType != typeof(KiotaProofTraitsTests))
                .SelectMany(type => TraitsOf(type, "Proves").Concat(TraitsOf(type, "Compiles"))).Distinct().Order(StringComparer.Ordinal));

    private static List<string> RunNowhere(IEnumerable<Type> types) =>
    [
        .. from type in types
           from test in type.GetMethods().Cast<MemberInfo>().Prepend(type)
           where ProvesKiota(test) && !NamesALanguage(test) && !NamesALanguage(type)
           select test == type ? type.Name : type.Name + "." + test.Name,
    ];

    private static bool ProvesKiota(MemberInfo test) => TraitsOf(test, "Category").Any(category => category is "KiotaProof" or "KiotaHostileProof");

    private static bool NamesALanguage(MemberInfo test) =>
        TraitsOf(test, "Proves").Any(language => ClientLanguage.Delivered.Any(delivered => delivered.Value == language));

    private static IEnumerable<string> TraitsOf(MemberInfo test, string name) =>
        test.GetCustomAttributes<TraitAttribute>().Where(trait => trait.Name == name).Select(trait => trait.Value);

    [Trait("Category", "KiotaProof")]
    private static class WithoutLanguage;

    [Trait("Category", "KiotaHostileProof"), Trait("Proves", "")]
    private static class WithAnEmptyLanguage;

    private static class OnOneTest
    {
        [Trait("Category", "KiotaProof")]
        public static void Proof()
        {
        }
    }

    [Trait("Category", "KiotaProof"), Trait("Proves", "python")]
    private static class InPython;
}

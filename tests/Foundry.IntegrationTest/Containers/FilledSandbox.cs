using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.PartnerMocks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>A sandbox repository that holds the delivered workflow and the mock of Lumen Bank, both as Foundry writes them.</summary>
internal static class FilledSandbox
{
    internal const string Mock = "acme-payments--lumen-bank";

    internal static async Task<SandboxFolder> OfAsync(IReadOnlyDictionary<string, string> environment)
    {
        var sandbox = new SandboxFolder(environment);
        await sandbox.CreateAsync();
        await sandbox.HoldAsync([.. new PartnerMockPublicationSources(null!, null!, null!, null!).Workflow().Files, .. Mocks("2.3.0")]);
        return sandbox;
    }

    /// <summary>The two files of the mock of Lumen Bank for this version of acme-payments, nothing masked.</summary>
    internal static IReadOnlyList<SandboxText> Mocks(string version)
    {
        var written = new YamlPartnerMockContracts().Written(new PartnerMockSource(
            PartnerMockName.Of(new ApiName("acme-payments"), new PartnerCompanyId("lumen-bank")), new ApiVersion(version), MockTrialExamples.Contract(version),
            [.. MockTrialExamples.Requests.GroupBy(example => example.Operation).Select(examples => new PartnerMockOperation(new OperationKey(examples.Key), PartnerMasks.None, _ => false, [.. examples]))], _ => false, WithheldTypeNames.None))!;
        return [new SandboxText($"mocks/{Mock}/openapi.json", written.Contract), new SandboxText($"mocks/{Mock}/examples.yaml", written.Examples)];
    }
}

using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>EP-004-S14: the binary and the library of Kiota are asked the same thing, the plan's.</summary>
public sealed class ClientGeneratorSettingsTests
{
    [Fact]
    public void Kiota_is_asked_the_client_of_the_plan_and_its_operations()
    {
        var plan = new ApiClientPlanViewModel(ApiIdentity.Of("acme-payments", "2.3.0"), "openapi: 3.0.3", "csharp", "AcmePaymentsClient", "AcmePayments", "src/Generated/AcmePayments", "1.35.0")
        {
            ContractFile = "src/Generated/AcmePayments-2.3.0.openapi.yaml",
            IncludePaths = ["/payments/{paymentId}/refunds#POST"],
            ExcludePaths = ["/methods/**"],
        };

        var settings = ClientGeneratorSettings.Of(plan);

        Assert.Equal(("csharp", "src/Generated/AcmePayments-2.3.0.openapi.yaml", "src/Generated/AcmePayments", "AcmePaymentsClient", "AcmePayments"),
            (settings.Language, settings.Contract, settings.Folder, settings.ClassName, settings.Namespace));
        Assert.Equal(GeneratorVersion.Of("1.35.0"), settings.Version);
        Assert.Equal(["/payments/{paymentId}/refunds#POST"], settings.IncludePaths);
        Assert.Equal(["/methods/**"], settings.ExcludePaths);
    }

    // The version is the plan's: a plan that names none asks nothing of Kiota.
    [Fact]
    public void A_plan_without_a_version_of_Kiota_is_refused()
    {
        var plan = new ApiClientPlanViewModel(ApiIdentity.Of("acme-payments", "2.3.0"), "openapi: 3.0.3", "csharp", "AcmePaymentsClient", "AcmePayments", "src/Generated/AcmePayments", " ")
        {
            ContractFile = "src/Generated/AcmePayments-2.3.0.openapi.yaml",
        };

        Assert.Throws<ArgumentException>(() => ClientGeneratorSettings.Of(plan));
    }
}

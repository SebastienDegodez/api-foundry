using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// The ownership filter of the saved audits (API ownership rule, §11 Isolation) with plain values: which audits a team space
/// sees, and which reads its decision needs (a read is made only when the rule asks for it).
/// </summary>
public sealed class AuditVisibilityTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Orders = new("orders-team");
    private static readonly RepositoryName PaymentRepository = new(Forge.GitHub, "payments/payment-api");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "orders/order-api");
    private static readonly ApiIdentity PaymentApi = ApiIdentity.Of("Payment API", "2.1");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");
    private static readonly ApiIdentity SharedApi = ApiIdentity.Of("Shared API", "1.0");
    private static readonly ApiIdentity GoneApi = ApiIdentity.Of("Gone API", "1.0");

    [Fact]
    public void AGitAuditIsShownOnlyWhileItsRepositoryAdmitsTheTeam()
    {
        var kept = new List<ContractAudited>
        {
            Audited(SourceKind.Git, "payment-api.yaml", PaymentApi),
            Audited(SourceKind.Microcks, "payment.yaml", PaymentApi),
        };
        var visibility = new AuditVisibility(Payments);

        Assert.Equal([SourceKind.Git, SourceKind.Microcks], visibility.Shown(kept, true, null).Select(audited => audited.Source()));
        Assert.Equal([SourceKind.Microcks], visibility.Shown(kept, false, null).Select(audited => audited.Source()));
    }

    [Fact]
    public void AMicrocksAuditIsShownOnlyWhileTheOwnerOfItsApiAdmitsTheTeamOrTheApiIsCommon()
    {
        var kept = new List<ContractAudited>
        {
            Audited(SourceKind.Microcks, "payment.yaml", PaymentApi),
            Audited(SourceKind.Microcks, "order.yaml", OrderApi),
            Audited(SourceKind.Microcks, "shared.yaml", SharedApi),
            Audited(SourceKind.Microcks, "gone.yaml", GoneApi),
        };
        var owners = new Dictionary<ApiIdentity, ApiOwner>
        {
            [PaymentApi] = ApiOwner.Of([Payments]),
            [OrderApi] = ApiOwner.Of([Orders]),
            [SharedApi] = ApiOwner.Common(),
        };

        var shown = new AuditVisibility(Payments).Shown(kept, false, owners);

        Assert.Equal([PaymentApi, SharedApi], shown.Select(audited => audited.Audit.Contract.Api));
    }

    [Fact]
    public void WithoutTheOwnersEveryMicrocksAuditIsKeptWhateverItsRepository()
    {
        var kept = new List<ContractAudited>
        {
            Audited(SourceKind.Microcks, "order.yaml", OrderApi),
            Audited(SourceKind.Git, "payment-api.yaml", PaymentApi),
        };

        var shown = new AuditVisibility(Payments).Shown(kept, false, null);

        Assert.Equal([SourceKind.Microcks], shown.Select(audited => audited.Source()));
    }

    [Fact]
    public void AnAuditIsAdmittedByItsOwnRuleAndAsksOnlyForTheReadItNeeds()
    {
        var visibility = new AuditVisibility(Payments);
        var file = Audited(SourceKind.File, "payment-api.yaml", PaymentApi);
        var git = Audited(SourceKind.Git, "payment-api.yaml", PaymentApi);
        var microcks = Audited(SourceKind.Microcks, "payment.yaml", PaymentApi);

        Assert.False(AuditVisibility.ReadsRepository(file));
        Assert.False(AuditVisibility.ReadsOwner(file));
        Assert.True(AuditVisibility.Admits(file, false, false));
        Assert.True(AuditVisibility.ReadsRepository(git));
        Assert.False(AuditVisibility.ReadsOwner(git));
        Assert.True(AuditVisibility.Admits(git, true, false));
        Assert.False(AuditVisibility.Admits(git, false, true));
        Assert.True(AuditVisibility.ReadsOwner(microcks));
        Assert.True(AuditVisibility.Admits(microcks, false, true));
        Assert.False(AuditVisibility.Admits(microcks, true, false));
    }

    [Fact]
    public void ARepositoryAdmitsTheTeamOnlyWhileItIsStillDeclaredAndItsOwnerAdmitsTheTeam()
    {
        var visibility = new AuditVisibility(Payments);

        Assert.True(AuditVisibility.Declares(PaymentRepository, PaymentRepository));
        Assert.True(visibility.OwnerAdmits(ApiOwner.Of([Payments])));
        Assert.False(visibility.OwnerAdmits(ApiOwner.Of([Orders])));
        Assert.False(AuditVisibility.Declares(OrderRepository, PaymentRepository));
        Assert.False(AuditVisibility.Declares(null, PaymentRepository));
    }

    private static ContractAudited Audited(SourceKind source, string artifact, ApiIdentity api)
    {
        var outline = ContractFixtures.Empty(api.Name.Value, api.Version.Value);
        var audit = new ContractAudit(new AuditedContract(api, new ContractOrigin(source, artifact)), Ruleset.Foundry().Audit(outline));
        return new ContractAudited(audit, DateTimeOffset.UnixEpoch);
    }
}

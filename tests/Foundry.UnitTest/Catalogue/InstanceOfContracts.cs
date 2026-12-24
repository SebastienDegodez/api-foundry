using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The Foundry instance: the page of each operation of the contracts of tests/Resources/reference/foundry-call it serves, read
/// by the real reader of contracts, its owner and its mock.
/// </summary>
internal sealed class InstanceOfContracts : ICallableOperationsGateway
{
    private static readonly Uri Microcks = new("https://microcks.acme.internal");

    private readonly ContractOperationsDescriptions reader = new(new YamlContractDescriptions());
    private readonly Dictionary<string, (ApiIdentity Api, ApiOwner Owner)> served = [];

    /// <summary>The accesses the instance serves in place of those of the contract.</summary>
    public DeclaredAccesses? Accesses { get; set; }

    /// <summary>An operation the instance serves beside those of the contract.</summary>
    public CallableOperation? Added { get; set; }

    public void Serve(ApiIdentity api, ApiOwner owner) => served[api.Name.Value] = (api, owner);

    public string MockOf(string api) => MockAddress.Of(Microcks, served[api].Api).Value;

    public async Task<ServedOperation> ServedAsync(ApiName api, OperationId operation, CancellationToken cancellationToken)
    {
        var (identity, owner) = served[api.Value];
        if (Added is { } added && added.Name.Identifier == operation)
        {
            return new ServedOperation(new CallableApi(owner, MockAddress.Of(Microcks, identity)), added) { Accesses = Accesses ?? DeclaredAccesses.Of(["http bearer"]) };
        }

        var file = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "foundry-call", identity.Name.Value + "-" + identity.Version.Value + ".yaml");
        var described = reader.Operations(await File.ReadAllTextAsync(file, cancellationToken))!.Operations.FirstOrDefault(candidate => candidate.Id == operation.Text)
            ?? throw new OperationNotFoundException(api, operation.Text);
        return new ServedOperation(
            new CallableApi(owner, MockAddress.Of(Microcks, identity)),
            new CallableOperation(new OperationName(new OperationKey(described.Key), operation), new CallableContract(new CallableFields(described.Fields.Select(Field)), new DeclaredStatuses([.. described.Responses]))))
        { Accesses = Accesses ?? DeclaredAccesses.Of([.. described.Security]) };
    }

    private static CallableField Field(DescribedField field) => new(
        new CallableSpot(Enum.Parse<CallPlace>(field.Place, ignoreCase: true), field.Name),
        new CallableRule(field.Required, new CallableType(
            new CallableKind(field.Type.Kind, field.Type.Items),
            new CallableValues([.. field.Rules.Values], new CallableRange(Bound(field.Rules.Minimum), Bound(field.Rules.Maximum))))));

    private static CallableBound? Bound(DescribedBound? bound) => bound is null ? null : new(bound.Value, bound.Exclusive);

    /// <summary>The words typed after the operation: the values of the path, then each named field with its value.</summary>
    public static CallArguments Typed(string typed)
    {
        var words = typed.Split(' ');
        var named = Array.FindIndex(words, word => word.StartsWith("--", StringComparison.Ordinal));
        var values = named < 0 ? words : words[..named];
        return new CallArguments([.. values], [.. words[values.Length..].Chunk(2).Select(option => new CallOption(option[0][2..], option[1]))]);
    }
}

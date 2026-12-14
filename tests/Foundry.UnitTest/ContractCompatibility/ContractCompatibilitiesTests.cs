using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>A classification that fails, whatever the failure, is unavailable (E1.14): the preview and the pull request still show, never a server error.</summary>
public sealed class ContractCompatibilitiesTests
{
    private static string[] Words(ContractCompatibilityViewModel viewed) =>
        [viewed.Algorithm, viewed.Compatibility, viewed.CurrentVersion, viewed.SuggestedVersion];

    private sealed class FailingShapes(Exception failure) : IContractShapes
    {
        public ContractShape Shape(string content) => throw failure;

        public ContractNames Names(string content) => throw failure;
    }

    private sealed class FixedShapes(ContractShape shape) : IContractShapes
    {
        public ContractShape Shape(string content) => shape;

        public ContractNames Names(string content) => new(string.Empty, []);
    }
}

using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.ContractCompatibility;
using Foundry.Domain.Contract;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>A classification that fails, whatever the failure, is unavailable (E1.14): the preview and the pull request still show, never a server error.</summary>
public sealed class ClassifyCompatibilityUseCaseTests
{
    [Fact]
    public void A_classification_that_fails_is_unavailable()
    {
        var failing = new ClassifyCompatibilityUseCase(new FailingShapes(new InvalidOperationException("broken shape")));
        var tooLarge = new ClassifyCompatibilityUseCase(new FailingShapes(new ContractNotReadableException(ContractNotReadableReason.TooLarge)));

        Assert.Equal(["diff.classifier v1", "unavailable", string.Empty, string.Empty], Words(failing.Classify("a", "b")));
        Assert.Equal(["diff.classifier v1", "unavailable", string.Empty, string.Empty], Words(tooLarge.Classify("a", "b")));
        Assert.Empty(failing.Classify("a", "b").Changes);
    }

    [Fact]
    public void A_classified_contract_is_written_with_its_published_words()
    {
        var current = new ContractShape(new ContractVersion("1.3.0"), new ShapeFacts([]));

        var viewed = new ClassifyCompatibilityUseCase(new FixedShapes(current)).Classify("a", "b");

        Assert.Equal(["diff.classifier v1", "unchanged", "1.3.0", "1.3.1"], Words(viewed));
        Assert.Empty(viewed.Changes);
    }

    [Fact]
    public void A_version_that_is_not_numbered_suggests_none()
    {
        var current = new ContractShape(new ContractVersion("v1"), new ShapeFacts([]));

        var viewed = new ClassifyCompatibilityUseCase(new FixedShapes(current)).Classify("a", "b");

        Assert.Equal(["diff.classifier v1", "unchanged", "v1", string.Empty], Words(viewed));
    }

    private static string[] Words(ContractCompatibilityViewModel viewed) =>
        [viewed.Algorithm, viewed.Compatibility, viewed.CurrentVersion, viewed.SuggestedVersion];

    private sealed class FailingShapes(Exception failure) : IContractShapes
    {
        public ContractShape Shape(string content) => throw failure;
    }

    private sealed class FixedShapes(ContractShape shape) : IContractShapes
    {
        public ContractShape Shape(string content) => shape;
    }
}

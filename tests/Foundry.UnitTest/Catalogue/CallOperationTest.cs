using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// What <see cref="CallOperationUseCase"/> sends to the mock (FR-501, FR-502): the body as JSON, the headers of JSON whatever
/// the contract declares, and nothing when the catalogue knows no mock or a field typed as JSON is none.
/// </summary>
public sealed class CallOperationTest
{
    private readonly RecordingMocks mocks = new();

    [Fact]
    public async Task The_body_is_JSON_and_the_headers_say_so()
    {
        await CallAsync(("city", "Orléans \"<b>\""), ("lines", """[{"sku": "s1"}]"""), ("tags", "a"), ("tags", "b"), ("billing.zip", "45"));

        var sent = Assert.Single(mocks.Sent);
        Assert.Equal("""{"city":"Orléans \"<b>\"","lines":[{"sku": "s1"}],"tags":["a","b"],"billing":{"zip":45}}""", sent.Body);
        Assert.Equal(("POST", "application/json", "application/json"), (sent.Method, sent.Headers["Accept"], sent.Headers["Content-Type"]));
        Assert.Equal(2, sent.Headers.Count);
    }

    [Theory]
    [InlineData("lines", "[{", "--lines")]
    [InlineData("lines", "", "--lines")]
    [InlineData("billing.map", "nope", "--billing.map")]
    public async Task A_field_typed_as_JSON_that_is_none_is_refused_and_nothing_is_sent(string field, string value, string argument)
    {
        var refused = await Assert.ThrowsAsync<CallArgumentRefusedException>(() => CallAsync((field, value)));

        Assert.Equal((CallArgumentFlaw.NotOfKind, argument, "JSON"), (refused.Flaw, refused.Argument, refused.Expected));
        Assert.Empty(mocks.Sent);
    }

    [Fact]
    public async Task Without_a_body_no_type_of_content_is_sent()
    {
        await new CallOperationUseCase(new Page(Mock(), []), new JsonCallBodies(), mocks).HandleAsync(Query(), TestContext.Current.CancellationToken);

        var sent = Assert.Single(mocks.Sent);
        Assert.Equal(string.Empty, sent.Body);
        Assert.Equal(["Accept"], sent.Headers.Keys);
    }

    [Fact]
    public async Task An_API_without_the_address_of_a_mock_is_not_called()
    {
        await Assert.ThrowsAsync<MockAddressUnknownException>(() => new CallOperationUseCase(new Page(null, []), new JsonCallBodies(), mocks).HandleAsync(Query(), TestContext.Current.CancellationToken));

        Assert.Empty(mocks.Sent);
    }

    private Task<CalledOperationViewModel> CallAsync(params (string Name, string Value)[] options) =>
        new CallOperationUseCase(new Page(Mock(), [
            Field("city", "string"), Field("lines", "array", "object"), Field("tags", "array", "string"),
            Field("billing", "object"), Field("billing.zip", "integer"), Field("billing.map", "object")]), new JsonCallBodies(), mocks)
            .HandleAsync(Query(options), TestContext.Current.CancellationToken);

    private static CallOperationQuery Query(params (string Name, string Value)[] options) =>
        new(new ApiName("acme-orders"), new OperationId("orders.create"), new CallArguments([], [.. options.Select(option => new CallOption(option.Name, option.Value))]));

    private static MockAddress Mock() => MockAddress.Of(new Uri("https://microcks.acme.internal"), ApiIdentity.Of("acme-orders", "1.0.0"));

    private static CallableField Field(string name, string kind, string? items = null) =>
        new(new CallableSpot(CallPlace.Body, name), new CallableRule(false, new CallableType(new CallableKind(kind, items), new CallableValues([], new CallableRange(null, null)))));

    private sealed class Page(MockAddress? mock, CallableField[] fields) : ICallableOperationsGateway
    {
        public Task<ServedOperation> ServedAsync(ApiName api, OperationId operation, CancellationToken cancellationToken) => Task.FromResult(new ServedOperation(
            new CallableApi(ApiOwner.Of([new TeamSpaceId("orders-team")]), mock),
            new CallableOperation(new OperationName(new OperationKey("POST /orders"), operation), new CallableContract(new CallableFields(fields), new DeclaredStatuses(["200"])))));
    }

    private sealed class RecordingMocks : IMicrocksMocksGateway
    {
        public List<MockRequest> Sent { get; } = [];

        public Task<MockAnswer> SendAsync(MockCall call, MockRequest request, CancellationToken cancellationToken)
        {
            Sent.Add(request);
            return Task.FromResult(new MockAnswer(200, "application/json", "{}"));
        }
    }
}

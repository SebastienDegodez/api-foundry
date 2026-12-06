using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Story #83: an operation whose request offers a stream (<c>stream</c>, a boolean) that no response describes
/// (<c>text/event-stream</c>) is reported <c>StreamingNotDescribed</c> and gets no example asking for the stream (E1.4,
/// AC-03). Port of StreamingNotDescribedTest.java.
/// </summary>
public sealed class StreamingNotDescribedTests
{
    private static readonly OperationKey Chat = new("POST /chat/completions");
    private static readonly OperationKey Models = new("GET /models");
    private static readonly MediaType Json = new("application/json");
    private static readonly MediaType EventStream = new("text/event-stream");

    [Fact]
    public void ReportsAnOperationOfferingAStreamItDoesNotDescribeAndKeepsItsOtherExamples()
    {
        var design = Design(Operation(Chat, Request(StreamOf("boolean"), "{\"messages\":[]}"), JsonResponse("200"), JsonResponse("429")));

        Assert.Equal([new DesignNotice(Chat, DesignNoticeReason.StreamingNotDescribed)], design.Notices());
        Assert.Equal("StreamingNotDescribed", DesignNoticeReason.StreamingNotDescribed.Text());
        Assert.Equal(["nominal", "declared-error-429"], Names(design, Chat));
    }

    [Fact]
    public void DesignsNoExampleWhoseRequestAsksForTheStreamTheContractDoesNotDescribe()
    {
        var design = Design(
            Operation(Chat, Request(StreamOf("boolean"), "{ \"messages\": [], \"stream\" : true }"), JsonResponse("200"), JsonResponse("429")),
            Operation(Models, new RequestSpecification(ParameterSpecifications.None(), null), JsonResponse("200"), JsonResponse("429")));

        Assert.Empty(Names(design, Chat));
        Assert.Equal(["nominal", "declared-error-429"], Names(design, Models));
        Assert.Equal([new DesignNotice(Chat, DesignNoticeReason.StreamingNotDescribed)], design.Notices());
    }

    [Fact]
    public void KeepsARequestThatDoesNotAskForTheStream()
    {
        var design = Design(Operation(Chat, Request(StreamOf("boolean"), "{\"stream\":false}"), JsonResponse("200"), JsonResponse("429")));

        Assert.Equal(["nominal", "declared-error-429"], Names(design, Chat));
    }

    [Fact]
    public void ReportsTheMissingErrorResponseBeforeTheUndescribedStream()
    {
        var design = Design(Operation(Chat, Request(StreamOf("boolean"), "{}"), JsonResponse("200")));

        Assert.Equal(
            [
                new DesignNotice(Chat, DesignNoticeReason.NoDeclaredErrorResponse),
                new DesignNotice(Chat, DesignNoticeReason.StreamingNotDescribed),
            ],
            design.Notices());
    }

    public static TheoryData<string, RequestSpecification, ResponseSpecification> NoUndescribedStream()
    {
        var describedStream = new ResponseSpecification("200", Content(Json), [Json, EventStream]);
        return new TheoryData<string, RequestSpecification, ResponseSpecification>
        {
            { "the stream is described", Request(StreamOf("boolean"), "{\"stream\":true}"), describedStream },
            { "stream is not a boolean", Request(StreamOf("string"), "{\"stream\":true}"), JsonResponse("200") },
            { "no stream property", Request([], "{\"stream\":true}"), JsonResponse("200") },
            { "no request body", new RequestSpecification(ParameterSpecifications.None(), null), JsonResponse("200") },
        };
    }

    [Theory]
    [MemberData(nameof(NoUndescribedStream))]
    public void NeitherReportsNorLeavesOutWhenNoStreamIsOfferedWithoutDescription(string reason, RequestSpecification request, ResponseSpecification success)
    {
        Assert.NotNull(reason);
        var design = Design(Operation(Chat, request, success, JsonResponse("429")));

        Assert.Empty(design.Notices());
        Assert.Equal(["nominal", "declared-error-429"], Names(design, Chat));
    }

    [Fact]
    public void AResponseBuiltFromItsContentDeclaresThatContentsMediaTypeOnly()
    {
        Assert.Equal([Json], new ResponseSpecification("200", Content(Json)).MediaTypes());
        Assert.Empty(new ResponseSpecification("204", (DeclaredContent?)null).MediaTypes());
    }

    private static ExampleDesign Design(params ContractOperation[] operations) =>
        ExampleDesigner.Standard().Design(
            new RestContract(ApiIdentity.Of("OpenAI-compatible API", "1.0.0"),
                new ContractPaths(new ContractOperations(operations), new UnresolvedReferences([]))),
            ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource()));

    private static List<string> Names(ExampleDesign design, OperationKey operation) =>
        [.. design.Examples.Stream().Where(example => example.Operation().Equals(operation)).Select(example => example.Name())];

    private static ContractOperation Operation(OperationKey key, RequestSpecification request, params ResponseSpecification[] responses) =>
        new(key, new OperationSpecification(request, new ResponseSpecifications(responses)));

    private static OrderedDictionary<string, SchemaSpecification> StreamOf(string type) =>
        new()
        {
            ["messages"] = Schema("array", SchemaMembers.None()),
            ["stream"] = Schema(type, SchemaMembers.None()),
        };

    private static RequestSpecification Request(OrderedDictionary<string, SchemaSpecification> properties, string example) =>
        new(ParameterSpecifications.None(),
            new SchemaSpecification(new DeclaredValues(new ExampleValue(example), EnumeratedValues.None()),
                new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, []), null))));

    private static SchemaSpecification Schema(string type, SchemaMembers members) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of(type), members));

    private static ResponseSpecification JsonResponse(string status) => new(status, Content(Json));

    private static DeclaredContent Content(MediaType mediaType) =>
        new(mediaType, new BodySpecification(null,
            new DeclaredExamples(new OrderedDictionary<string, ExampleValue> { ["example"] = new ExampleValue("{}") })));
}

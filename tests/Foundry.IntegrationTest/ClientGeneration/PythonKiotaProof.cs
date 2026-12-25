using Foundry.Domain.ClientGeneration;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>The proof in Python: the client imported and called in the container of the consumer, on the oldest Python supported.</summary>
public sealed class PythonKiotaProof(PythonConsumer python) : KiotaProof(ClientLanguage.Python)
{
    private const string Program = "src/checkout/prove.py";

    private protected override async Task<ProcessRun> CallAsync(DirectoryInfo checkout, ClientName name, CancellationToken token)
    {
        await WriteAsync(Program, ProgramOf(name), token);
        return await python.CallAsync(checkout, Program, name.Root, token);
    }

    private string ProgramOf(ClientName name) => $$"""
        import asyncio
        import json

        from {{name.Value}}.models.order_request import OrderRequest
        from {{name.Value}}.models.problem import Problem
        from {{name.Value}}.order_api13_client import {{name.ClassName}}
        from kiota_abstractions.api_error import APIError
        from kiota_abstractions.authentication import AnonymousAuthenticationProvider
        from kiota_bundle.default_request_adapter import DefaultRequestAdapter
        from kiota_http.kiota_client_factory import KiotaClientFactory
        from kiota_serialization_json.json_parse_node_factory import JsonParseNodeFactory
        from kiota_serialization_json.json_serialization_writer_factory import JsonSerializationWriterFactory

        JSON = "application/json"
        received = []


        async def record(response):
            received.append(response.status_code)


        def written(answer):
            writer = JsonSerializationWriterFactory().get_serialization_writer(JSON)
            writer.write_object_value(None, answer)
            return json.dumps(json.loads(writer.get_serialized_content()))


        async def prove():
            http = KiotaClientFactory.create_with_default_middleware()
            http.event_hooks["response"].append(record)
            client = {{name.ClassName}}(DefaultRequestAdapter(AnonymousAuthenticationProvider(), http_client=http))
            with open("{{ExamplesFile}}", encoding="utf-8") as file:
                examples = json.load(file)
            for example in examples:
                request = JsonParseNodeFactory().get_root_parse_node(JSON, json.dumps(example["request"]).encode()).get_object_value(OrderRequest)
                try:
                    answer = await client.orders.post(request)
                    print(example["name"], received[-1], written(answer), type(answer).__name__, sep="\t")
                except Problem as problem:
                    print(example["name"], problem.response_status_code, written(problem), "Problem", sep="\t")
                except APIError as undeclared:
                    print(example["name"], undeclared.response_status_code, "null", "APIError", sep="\t")


        asyncio.run(prove())
        """;
}

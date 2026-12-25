using Foundry.Domain.ClientGeneration;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>The proof in Java: the client compiled by Maven and called in the container of the consumer, on the oldest Java supported.</summary>
public sealed class JavaKiotaProof(JavaConsumer java) : KiotaProof(ClientLanguage.Java)
{
    /// <summary>A resource of the project: Maven puts it beside the classes.</summary>
    private protected override string ExamplesFile => "src/main/resources/examples.json";

    private protected override async Task<ProcessRun> CallAsync(DirectoryInfo checkout, ClientName name, CancellationToken token)
    {
        await WriteAsync("src/main/java/com/acme/checkout/Prove.java", ProgramOf(name), token);
        return await java.CallAsync(checkout, "com.acme.checkout.Prove", token);
    }

    private static string ProgramOf(ClientName name) => $$"""
        package com.acme.checkout;

        import com.google.gson.JsonElement;
        import com.google.gson.JsonObject;
        import com.google.gson.JsonParser;
        import com.microsoft.kiota.ApiException;
        import com.microsoft.kiota.authentication.AnonymousAuthenticationProvider;
        import com.microsoft.kiota.bundle.DefaultRequestAdapter;
        import com.microsoft.kiota.http.KiotaClientFactory;
        import com.microsoft.kiota.serialization.KiotaJsonSerialization;
        import {{name.Namespace}}.{{name.ClassName}};
        import {{name.Namespace}}.models.Order;
        import {{name.Namespace}}.models.OrderRequest;
        import {{name.Namespace}}.models.Problem;
        import java.io.InputStreamReader;
        import java.io.Reader;
        import java.nio.charset.StandardCharsets;
        import okhttp3.Response;

        public final class Prove {
            public static void main(String[] arguments) throws Exception {
                int[] status = new int[1];
                {{name.ClassName}} client = new {{name.ClassName}}(new DefaultRequestAdapter(new AnonymousAuthenticationProvider(), null, null,
                    KiotaClientFactory.create().addInterceptor(chain -> {
                        Response response = chain.proceed(chain.request());
                        status[0] = response.code();
                        return response;
                    }).build()));
                try (Reader examples = new InputStreamReader(Prove.class.getResourceAsStream("/examples.json"), StandardCharsets.UTF_8)) {
                    for (JsonElement read : JsonParser.parseReader(examples).getAsJsonArray()) {
                        JsonObject example = read.getAsJsonObject();
                        OrderRequest request = KiotaJsonSerialization.deserialize(example.get("request").toString(), OrderRequest::createFromDiscriminatorValue);
                        String answer;
                        try {
                            Order order = client.orders().post(request);
                            answer = status[0] + "\t" + KiotaJsonSerialization.serializeAsString(order) + "\tOrder";
                        } catch (Problem problem) {
                            answer = problem.getResponseStatusCode() + "\t" + KiotaJsonSerialization.serializeAsString(problem) + "\tProblem";
                        } catch (ApiException undeclared) {
                            answer = undeclared.getResponseStatusCode() + "\tnull\tApiException";
                        }
                        System.out.println(example.get("name").getAsString() + "\t" + answer);
                    }
                }
            }
        }
        """;
}

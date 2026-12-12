using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The simulated Azure DevOps itself (<see cref="AzureDevOpsSimulation"/>): each JS dispatcher accepts the request Foundry
/// sends and refuses it broken, refuses a request without the sign-in page suppressed, and checks the token.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class AzureDevOpsSimulationTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Repository = "3f2a7c1e-5b4d-4e6f-8a9b-0c1d2e3f4a5b";
    private const string Git = "/contoso/Payments/_apis/git/repositories/" + Repository;
    private const string Contracts = "/contoso/Payments/_apis/git/repositories/payments-contracts";
    private const string Base = "5a9c0e3f1b2d4c6e8f0a1b2c3d4e5f6a7b8c9d0e";
    private const string Pushed = "8d2f3b6c4e5a7f9b1c3d4e5f6a7b8c9d0e1f2a3b";
    private const string Zero = "0000000000000000000000000000000000000000";

    private const string Rights = "{'alwaysAllowAdministrators':false,'evaluations':["
        + "{'securityNamespaceId':'2e9eb7ed-3c0a-47d4-87c1-0ffdd275fd87','token':'repoV2/9e8d7c6b-5a4f-4e3d-8c2b-1a0f9e8d7c6b/"
        + Repository + "','permissions':{0}},"
        + "{'securityNamespaceId':'2e9eb7ed-3c0a-47d4-87c1-0ffdd275fd87','token':'repoV2/9e8d7c6b-5a4f-4e3d-8c2b-1a0f9e8d7c6b/"
        + Repository + "','permissions':16384}]}";

    private const string Push = "{'refUpdates':[{'name':'refs/heads/foundry/order-api-1.3-7f3a9c2e','oldObjectId':'{0}'}],"
        + "'commits':[{'comment':'foundry: examples for Order API 1.3','changes':[{'changeType':'add',"
        + "'item':{'path':'{1}'},'newContent':{'contentType':'rawtext','content':"
        + "'apiVersion: mocks.microcks.io/v1alpha1\\nkind: APIExamples\\nmetadata:\\n  name: Order API\\n'}}]}]}";

    private const string PullRequest = "{'sourceRefName':'refs/heads/foundry/order-api-1.3-7f3a9c2e',"
        + "'targetRefName':'{0}','title':'foundry: examples for Order API 1.3','description':'Exemples relus par Karim.'}";

    private const string Ref = "[{'name':'refs/heads/foundry/order-api-1.3-{0}','oldObjectId':'{1}','newObjectId':'{2}'}]";

    private static readonly HttpClient Http = new(new SocketsHttpHandler { AllowAutoRedirect = false });

    [Theory]
    // the read of a contract on main, then without its content asked
    [InlineData("read", "GET", "/contoso/Payments/_apis/git/repositories/order-api/items?path=%2Fopenapi.yaml&versionDescriptor.versionType=branch&versionDescriptor.version=main&includeContent=true", null, 200)]
    [InlineData("read broken", "GET", "/contoso/Payments/_apis/git/repositories/order-api/items?path=%2Fopenapi.yaml&versionDescriptor.versionType=branch&versionDescriptor.version=main", null, 400)]
    // the files of main listed, then a listing that also asks a path
    [InlineData("list", "GET", "/contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main", null, 200)]
    [InlineData("list broken", "GET", "/contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main&path=%2F", null, 400)]
    [InlineData("list with content", "GET", "/contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main&includeContent=true", null, 400)]
    // the repository, then one of another project
    [InlineData("repository", "GET", "/contoso/Payments/_apis/git/repositories/order-api", null, 200)]
    [InlineData("repository broken", "GET", "/contoso/Claims/_apis/git/repositories/order-api", null, 404)]
    // the rights evaluated, then another right
    [InlineData("rights", "POST", "/contoso/_apis/security/permissionevaluationbatch", "RIGHTS 16", 200)]
    [InlineData("rights broken", "POST", "/contoso/_apis/security/permissionevaluationbatch", "RIGHTS 4", 400)]
    // the base branch listed, then another repository's
    [InlineData("refs", "GET", Git + "/refs?filter=heads%2Fmain", null, 200)]
    [InlineData("refs broken", "GET", "/contoso/Payments/_apis/git/repositories/other/refs?filter=heads%2Fmain", null, 400)]
    // the branch created at the base commit, then moved from another commit
    [InlineData("branch created", "POST", Git + "/refs", "REF 7f3a9c2e " + Zero + " " + Base, 200)]
    [InlineData("branch created broken", "POST", Git + "/refs", "REF 7f3a9c2e " + Pushed + " " + Base, 400)]
    // the push moving the created branch from the base commit, then one creating the branch itself, then another file
    [InlineData("push", "POST", Git + "/pushes", "PUSH " + Base + " /examples/order-api-1.3.examples.yaml", 201)]
    [InlineData("push creating the branch", "POST", Git + "/pushes", "PUSH " + Zero + " /examples/order-api-1.3.examples.yaml", 400)]
    [InlineData("push broken", "POST", Git + "/pushes", "PUSH " + Base + " /examples/other.yaml", 400)]
    // the pull request onto main, then onto another branch
    [InlineData("pull request", "POST", Git + "/pullrequests", "PULL refs/heads/main", 201)]
    [InlineData("pull request broken", "POST", Git + "/pullrequests", "PULL refs/heads/develop", 400)]
    // the branch deleted from the pushed commit, then from another one
    [InlineData("delete", "POST", Git + "/refs", "REF unopened " + Pushed + " " + Zero, 200)]
    [InlineData("delete broken", "POST", Git + "/refs", "REF unopened " + Base + " " + Zero, 400)]
    // the branch whose push is refused deleted from the base commit, then from the pushed one
    [InlineData("delete unpushed", "POST", Git + "/refs", "REF blocked " + Base + " " + Zero, 200)]
    [InlineData("delete unpushed broken", "POST", Git + "/refs", "REF blocked " + Pushed + " " + Zero, 400)]
    // the active pull requests of a bound repository, then all of them; the changes of its last iteration, then of another
    [InlineData("active pull requests", "GET", Contracts + "/pullrequests?searchCriteria.status=active&$top=100", null, 200)]
    [InlineData("active pull requests broken", "GET", Contracts + "/pullrequests?searchCriteria.status=all&$top=100", null, 400)]
    [InlineData("iterations", "GET", Contracts + "/pullrequests/42/iterations", null, 200)]
    [InlineData("iterations broken", "GET", Contracts + "/pullrequests/43/iterations", null, 400)]
    [InlineData("changes", "GET", Contracts + "/pullrequests/42/iterations/2/changes?$top=100", null, 200)]
    [InlineData("changes broken", "GET", Contracts + "/pullrequests/42/iterations/1/changes?$top=100", null, 400)]
    public async Task Each_dispatcher_accepts_the_request_Foundry_sends_and_refuses_it_broken(string name, string method, string path, string? body, int status) =>
        Assert.True(status == await SendAsync(method, path, body, Token(AzureDevOpsSimulation.WriteToken), suppressed: true), name);

    [Theory]
    [InlineData("repository", "GET", "/contoso/Payments/_apis/git/repositories/order-api", null, 400)]
    [InlineData("list", "GET", "/contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main", null, 400)]
    [InlineData("rights", "POST", "/contoso/_apis/security/permissionevaluationbatch", "RIGHTS 16", 400)]
    [InlineData("branch created", "POST", Git + "/refs", "REF 7f3a9c2e " + Zero + " " + Base, 400)]
    [InlineData("pull request", "POST", Git + "/pullrequests", "PULL refs/heads/main", 400)]
    public async Task Each_dispatcher_refuses_a_request_without_the_sign_in_page_suppressed(string name, string method, string path, string? body, int status) =>
        Assert.True(status == await SendAsync(method, path, body, Token(AzureDevOpsSimulation.WriteToken), suppressed: false), name);

    [Theory]
    [InlineData("no token", "GET", "/contoso/Payments/_apis/git/repositories/order-api", null, null, 401)]
    [InlineData("unknown token", "GET", "/contoso/Payments/_apis/git/repositories/order-api", null, "Basic Om5vdC1rbm93bg==", 401)]
    [InlineData("read token pushes", "POST", Git + "/pushes", "PUSH " + Base + " /examples/order-api-1.3.examples.yaml", "READ", 401)]
    [InlineData("read token creates the branch", "POST", Git + "/refs", "REF 7f3a9c2e " + Zero + " " + Base, "READ", 401)]
    [InlineData("read token lists", "GET", "/contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main", null, "READ", 200)]
    [InlineData("unknown token lists", "GET", "/contoso/Payments/_apis/git/repositories/order-api/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version=main", null, "Basic Om5vdC1rbm93bg==", 401)]
    [InlineData("read token evaluates", "POST", "/contoso/_apis/security/permissionevaluationbatch", "RIGHTS 16", "READ", 401)]
    [InlineData("code token evaluates", "POST", "/contoso/_apis/security/permissionevaluationbatch", "RIGHTS 16", "CODE", 401)]
    [InlineData("code token pushes", "POST", Git + "/pushes", "PUSH " + Base + " /examples/order-api-1.3.examples.yaml", "CODE", 201)]
    [InlineData("expired token", "GET", "/contoso/Payments/_apis/git/repositories/order-api", null, "EXPIRED", 203)]
    [InlineData("expired token pushes", "POST", Git + "/pushes", "PUSH " + Base + " /examples/order-api-1.3.examples.yaml", "EXPIRED", 203)]
    public async Task Each_dispatcher_checks_the_token(string name, string method, string path, string? body, string? authorization, int status)
    {
        var header = authorization switch
        {
            "READ" => Token(AzureDevOpsSimulation.ReadToken),
            "CODE" => Token(AzureDevOpsSimulation.CodeToken),
            "EXPIRED" => Token(AzureDevOpsSimulation.ExpiredToken),
            _ => authorization,
        };
        Assert.True(status == await SendAsync(method, path, body, header, suppressed: true), name);
    }

    private async Task<int> SendAsync(string method, string path, string? body, string? authorization, bool suppressed)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(AzureDevOpsSimulation.Simulation.Url(infrastructure) + path));
        request.Headers.TryAddWithoutValidation("Accept", "application/json");
        if (suppressed)
        {
            request.Headers.TryAddWithoutValidation("X-TFS-FedAuthRedirect", "Suppress");
        }
        if (authorization is not null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }
        request.Content = new ByteArrayContent(body is null ? [] : Encoding.UTF8.GetBytes(Json(body)));
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var response = await Http.SendAsync(request, TestContext.Current.CancellationToken);
        return (int)response.StatusCode;
    }

    /// <summary>The body a word names, its placeholders filled in order, single quotes made double.</summary>
    private static string Json(string body)
    {
        var words = body.Split(' ');
        var template = words[0] switch
        {
            "RIGHTS" => Rights,
            "PUSH" => Push,
            "PULL" => PullRequest,
            _ => Ref,
        };
        var json = template;
        for (var index = 1; index < words.Length; index++)
        {
            json = json.Replace("{" + (index - 1).ToString(CultureInfo.InvariantCulture) + "}", words[index], StringComparison.Ordinal);
        }
        return json.Replace('\'', '"');
    }

    private static string Token(string token) => "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(":" + token));
}

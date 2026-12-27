using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// A repository as Azure DevOps addresses it: its organization (the collection on Azure DevOps Server), its project and its
/// name, from a repository of the forge <c>azure-devops</c> (<c>contoso/Payments/order-api</c>).
/// </summary>
internal sealed record AzureDevOpsRepository(string Organization, string Project, string Name)
{
    /// <summary>This repository, when it lives on Azure DevOps; none on another forge.</summary>
    public static AzureDevOpsRepository? Of(RepositoryName repository)
    {
        if (repository.Forge != Forge.AzureDevOps)
        {
            return null;
        }
        var segments = repository.Value.Split('/');
        return new AzureDevOpsRepository(segments[0], segments[1], segments[2]);
    }

    /// <summary><c>/{organization}/{project}/_apis/git/repositories/{repository}</c>.</summary>
    public string Path(string repository) => "/" + Organization + "/" + Project + "/_apis/git/repositories/" + repository;

    /// <summary><c>/{organization}/{project}/_apis/git/repositories/{name}</c>.</summary>
    public string Path() => Path(Name);

    /// <summary><c>organization/project/repository</c>, as a person names it.</summary>
    public string Named() => Organization + "/" + Project + "/" + Name;

    /// <summary><c>/{organization}/{project}/_apis/policy/evaluations</c>.</summary>
    public string PolicyEvaluations() => "/" + Organization + "/" + Project + "/_apis/policy/evaluations";

    /// <summary><c>/{organization}/{project}/_apis/build/definitions</c>.</summary>
    public string BuildDefinitions() => "/" + Organization + "/" + Project + "/_apis/build/definitions";

    /// <summary><c>/{organization}/{project}/_apis/pipelines</c>.</summary>
    public string Pipelines() => "/" + Organization + "/" + Project + "/_apis/pipelines";

    /// <summary>The page of a run of a pipeline, <c>https://dev.azure.com/{organization}/{project}/_build/results?buildId={id}</c>.</summary>
    public Uri Run(string id) => new("https://dev.azure.com/" + Organization + "/" + Project + "/_build/results?buildId=" + id);

    /// <summary><c>/{organization}/_apis/connectionData</c>, which every token may ask and which is still in preview: its <c>instanceId</c> is the identifier of the organization.</summary>
    public string ConnectionData() => "/" + Organization + "/_apis/connectionData?api-version=7.1-preview.1";

    /// <summary><c>/{organization}/_apis/securitynamespaces/{namespace}</c>.</summary>
    public string SecurityNamespace(string id) => "/" + Organization + "/_apis/securitynamespaces/" + id;

    /// <summary><c>/{organization}/_apis/security/permissionevaluationbatch</c>.</summary>
    public string PermissionEvaluation() => "/" + Organization + "/_apis/security/permissionevaluationbatch";
}

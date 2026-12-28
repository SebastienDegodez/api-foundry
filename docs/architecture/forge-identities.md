# Forge identities

What an administrator creates so that Foundry reads contracts and opens pull requests in a team's repositories. Foundry acts with its own identity, never with the person's. It creates no repository: an administrator creates each repository and gives it to Foundry. The Helm values and their variables are listed in [deployment](deployment.md#key-settings).

```
GitHub / GitHub Enterprise Server ── one GitHub App ── installed on the chosen repositories
Azure DevOps (Services or Server) ── one identity  ── service principal (Microsoft Entra) or PAT
```

Both are optional: without them, Foundry runs and the team space shows « GitHub indisponible » or « Azure DevOps indisponible ».

## GitHub App

Foundry signs in as one GitHub App. For each request, it takes a short-lived installation token limited to one repository and to the permissions that request needs. It keeps no token.

### Create the App

Create it on the organization that owns the repositories (*Organization settings › Developer settings › GitHub Apps › New GitHub App*). On GitHub Enterprise Server, create it on that server.

| Field | Value |
|---|---|
| GitHub App name | Free, for instance `api-foundry-acme` |
| Homepage URL | Foundry's address |
| Callback URL, Setup URL | Empty |
| Webhook | Untick *Active*: Foundry receives no webhook |
| Where can this GitHub App be installed? | *Only on this account*; *Any account* when several organizations use the same instance |

Repository permissions:

| Permission | Access | Used for |
|---|---|---|
| Metadata | Read-only | Mandatory, set by GitHub |
| Contents | Read and write | Read the contracts, push the branch of a pull request, merge it, start the regeneration of an SDK repository (`repository_dispatch`) |
| Pull requests | Read and write | Open, update, read and merge Foundry's pull requests |
| Workflows | Read and write | Only when Foundry initializes an SDK repository, or gives its workflow to the sandbox repository: the pull request holds a CI workflow under `.github/workflows/` |
| Checks | Read-only | Only for the sandbox repository: Foundry merges the mocks of the partners once their check succeeds |

No organization permission and no account permission. Foundry asks for only the permissions an exchange needs: an App granted more never receives a token with more.

### Keep the key

1. On the App's page, note the **App ID**.
2. Under *Private keys*, generate a key. GitHub downloads a `.pem` file.
3. Store it in a Secret of Foundry's namespace and delete the downloaded file:

   ```sh
   kubectl create secret generic foundry-github-app --from-file=private-key.pem=./api-foundry-acme.private-key.pem
   ```

4. Set the chart values:

   ```yaml
   githubApp:
     appId: "123456"
     apiUrl: https://api.github.com            # GitHub Enterprise Server: https://github.example.com/api/v3
     existingSecret: foundry-github-app
     installUrl: https://github.com/apps/api-foundry-acme/installations/new
   ```

To rotate the key, generate a new one, replace the Secret, restart Foundry, then delete the former key on GitHub.

### Install the App

Install it on the organization with *Only select repositories*, and choose the repositories of the teams: contracts, examples, team settings, SDK repositories. A team can follow `installUrl` from its team space's first launch.

Installing is not enough: a team space reaches a repository only when an administrator binds it (`teamSpaces.githubBindings`, or the zone *Spaces* of the Administration) and the team names it in its `.foundry/config.yaml`.

Never add the App to a ruleset or branch protection bypass list: the forge's protections stay the last guard of an automatic merge.

## Azure DevOps

Foundry uses one identity on Azure DevOps Services (`https://dev.azure.com`) or Azure DevOps Server. Its token is a file mounted from a Secret, read again at each exchange: a token replaced in the Secret is taken without a restart.

### Service principal (recommended)

`azureDevOps.tokenKind: bearer`. The identity belongs to no person.

1. In Microsoft Entra ID, create an app registration (or a managed identity) for Foundry.
2. In the Azure DevOps organization, *Organization settings › Users › Add users*: add the service principal with the *Basic* access level, in the projects of the teams.
3. On each repository given to Foundry (*Project settings › Repositories › Security*), allow:

   | Permission | Used for |
   |---|---|
   | Read | Read the contracts and the pull requests |
   | Contribute | Push the branch of a pull request, merge it |
   | Create branch | Create that branch |
   | Contribute to pull requests | Open and update the pull request |

4. Foundry does not ask Entra for tokens: a job of the operator writes into the Secret a fresh access token for Azure DevOps (resource `499b84ac-1321-427f-aa17-267ca6975798`) before the former expires.

### Personal access token

`azureDevOps.tokenKind: pat`. Create it with a dedicated service account, never a person's account: the pull requests carry its name.

- Organization: the one of the teams' repositories, or *All accessible organizations*.
- Scope: *Code › Read & write*. *Code › Read* is enough for an instance that only reads contracts. SDK repositories also need *Build › Read & execute* and the scope the evaluation of its own rights asks for ([SDK repositories](#sdk-repositories)).
- Expiration: the longest the organization allows; replace the Secret before it expires.

The account needs the same repository permissions as the service principal.

### Set the chart

```sh
kubectl create secret generic foundry-azure-devops --from-file=token=./token
```

```yaml
azureDevOps:
  apiUrl: https://dev.azure.com                 # Azure DevOps Server: https://tfs.example.com/tfs
  tokenKind: bearer                             # or pat
  existingSecret: foundry-azure-devops
```

Then bind the repositories to the team spaces, in the settings (`teamSpaces.azureDevOpsBindings`) or from the Administration. Never put the identity on a branch policy bypass list.

## SDK repositories

To initialize an SDK repository, an administrator creates it empty on the forge, gives it to Foundry (GitHub: add it to the App's installation; Azure DevOps: the permissions above), and binds it to the team space. Foundry then opens the first pull request in it. On GitHub this needs the *Workflows* permission above.

On Azure DevOps, Foundry creates the pipeline of the repository, runs it on the branch, then opens the pull request. Give its identity, beside the repository permissions above:

| Where | Permission | Used for |
|---|---|---|
| *Project settings › Pipelines*, security of all pipelines | Create build pipeline | Create the pipelines of `azure-pipelines.yml` and `azure-pipelines-regenerate.yml` |
| Same | Queue builds | Run the first on the branch of the initialization, the second on the default branch when a new contract is in force |

Foundry checks these permissions, and those of the repository, when the administrator gives it the repository, and names each one missing. With a personal access token, two scopes are added to *Code › Read & write*: *Build › Read & execute*, and the one that lets it ask for its own permissions. Microsoft does not document a scope of its own for that question: when Foundry answers that it may not ask for its rights, add *Security › Manage*, or use a service principal, which has no scope. The organization needs a Microsoft-hosted parallel job: without one the pull request opens, but its run fails at once with « No hosted parallelism has been purchased or granted ». The free one comes once an Azure subscription is linked to the organization (*Organization settings › Billing*). The description of the pull request links the run: Azure DevOps does not list it among the checks.

Two limits:

- Azure DevOps holds SDK repositories in .NET alone; the ones in Python and in Java are on GitHub.
- Azure DevOps Services (`https://dev.azure.com`) alone holds SDK repositories: an Azure DevOps Server has no agent hosted by Microsoft. Foundry refuses to be given one there, naming *Azure DevOps Server*.
- The names of the organization, of the project and of the repository hold unaccented letters, digits, `.`, `_` and `-` only: a project named with a space or an accent is refused. Rename it, or put the SDK repository in another project.

The pipeline runs again on a pull request only with a branch policy (*Project settings › Repositories › Policies › Build validation*), which the team adds if it wants one.

On GitHub, an SDK repository regenerates itself by its own workflow. Its administrator does once, in the settings of the repository: *Actions › General › Workflow permissions*, tick *Allow GitHub Actions to create and approve pull requests* (an organization may forbid it); *Secrets and variables › Actions › Variables*, set `FOUNDRY_URL` and `FOUNDRY_CLI_VERSION` only when they differ from the ones written in `.github/workflows/regenerate.yml`. The repository of the contract must be bound to the team space (`teamSpaces.githubBindings`): Foundry looks for the commit of the contract there.

On Azure DevOps, it regenerates itself by its own pipeline, `azure-pipelines-regenerate.yml`, which Foundry creates and starts. Three things are done once:

1. An administrator of Foundry declares the organization in the Administration ([trusted forges](../domain/event-model/trusted-forges/README.md)). Without it, the pipeline is refused.
2. The administrator of the project gives, on the SDK repository (*Project settings › Repositories › Security*), *Contribute*, *Create branch* and *Contribute to pull requests*, and *Force push* when someone else created `foundry/regenerate-sdk-dotnet`, to the build identity: `<project> Build Service (<organization>)`, or `Project Collection Build Service (<organization>)` when the project does not limit the scope of its jobs. The pipeline names a right that is missing.
3. The repository of the contract, on GitHub or Azure Repos, is bound to the team space.

The pipeline pushes a branch with the identity of the build: no person approves it, so keep a policy on the default branch. No other pipeline reads the contract, but whoever may edit or queue this one [may still read it](../domain/event-model/trusted-forges/README.md#limits) without a merge: give *Edit build pipeline* and *Queue builds* to few people.

**Confirm it on a real pipeline first.** Foundry reads the repository, the branch and the pipeline in three claims Microsoft does not document, `rpo_id`, `rpo_ref` and `def_id`. If Azure DevOps wrote them otherwise, the pipeline would be refused; nothing would open by mistake. The log of Foundry says what the token named and what was expected.

Foundry remembers the identifier the forge gives an SDK repository from the first contract it follows for it, and lets no other repository of the same name read the contract. When a repository was deleted by mistake, restore it on the forge: it keeps its identifier. When it was created again on purpose, an operator of the instance deletes the lines of that API and language from `sdk-contracts.jsonl`, or from the table `sdk_contracts`: the next pass learns the new identifier and starts the regeneration.

## Sandbox repository

The repository the mocks of the partner companies are imported from ([deployment](deployment.md#mocks-of-the-partner-companies)). An administrator creates it empty, adds it to the App's installation, and declares it in the Administration; no team space binds it. The App needs *Contents*, *Pull requests* and *Workflows* in writing and *Checks* in reading: Foundry checks them when the repository is declared, and names each one missing. An App created before that permission asks the organization to accept it.

Foundry merges there the pull requests of the mocks, which hold its own commits alone and change exactly what it wants, never the one of the workflow. Merge commits must be allowed. A branch protection may require the check `foundry-mocks`; one that requires a review stops the mocks, and the App must not bypass it.

On GitHub only: Foundry refuses a sandbox repository on Azure DevOps.

# Screen commands

Everything a screen does, the CLI does too (E5.4, « L'IHM ne fait rien que la CLI ne sache faire »). Beyond `foundry generate`, `foundry audit` and `foundry review`, a pipeline runs the actions of these screens on the shared Foundry instance:

- Sources: the HAR import.
- Quality: the divergences (type Traffic).
- Workflows: from traffic, and completing an Arazzo document.
- Audit: the correction.
- Delivery preview: the pull request.

Each command calls the HTTP endpoint the screen calls, so it runs the same use case, with the same isolation and the same journal. No new command, event or read model is added. Every command's exit code can be used in a pipeline, and `--lang fr` (or `--language`, else `LANG`) puts its messages and Foundry's refusals in French.

Contexts: those of the features below, unchanged. Entry point: `Foundry.Cli`. Instance: `--foundry-url`, else `FOUNDRY_URL`. Token: `FOUNDRY_TOKEN`, sent over HTTPS only, except on the loopback interface; one of the identity provider, or a [personal token](../personal-tokens/README.md), whose refusal says « Token revoked », « Token expired », « Personal tokens are disabled by the administrator », « Sign in to Foundry again to reactivate this token » or « Too many calls, try again in a minute » when it is so. Team space: `--team-space-id`, else `FOUNDRY_TEAM_SPACE`.

## Create the token of the CLI

1. On the web page of Foundry, open « My tokens ».
2. Name the token after where it will serve, choose the team space, the permission and the duration. Reading is enough for `foundry apis`, `foundry call`, `foundry client generate` and `foundry divergences`; Generation for `foundry generate`, `foundry traffic` and `foundry workflows --arazzo`; Proposal for the decisions of `foundry review`, `foundry pr` and `foundry correction --open`.
3. Copy the token: it is shown once. A lost token is replaced by another one.
4. Give it to the CLI without writing it in a file of the repository nor in the history of the shell, for example `read -rs FOUNDRY_TOKEN && export FOUNDRY_TOKEN`, with the address of Foundry in `FOUNDRY_URL`.

The token names its team space: `--team-space-id` is not needed. The CLI says « This token does not allow proposing » when its permission is too low, and « Token expired » once its last day is over, 90 days after its creation at most.

## Run a screen's action from the CLI

Trigger: a pipeline step running one of the commands below.

| Command | Screen and endpoint | Use case | Exit code |
| --- | --- | --- | --- |
| `foundry traffic --har <file>` | Sources, zone 3; `POST /api/traffic/har` | `ImportHarFile` ([HAR import](../har-import/README.md)) | 0 imported; 1 refused (a credential in the file, too large) |
| `foundry divergences [--api <name>:<version>]` | Quality, type Traffic; `GET /api/traffic/divergences` | `ListFieldDivergences` ([field divergences](../field-divergences/README.md)) | 2 when a divergence is listed; 1 when none is but a contract was not reached; 0 otherwise, an API not observed included |
| `foundry workflows --from-traffic --contract <file> [--header <name>]` | Workflows, « Build from traffic »; `POST /api/workflows/traffic`, then `/file` with the preview's digest | `PreviewTrafficWorkflows`, `DownloadTrafficWorkflow` ([traffic workflows](../traffic-workflows/README.md)) | 0 every workflow written; 2 when its checks fail, and that file is not written |
| `foundry workflows --arazzo <file> --contract <file>` | Workflows, « Complete the examples »; `POST /api/workflows/arazzo-examples` | `GenerateArazzoExamples` ([Arazzo examples](../arazzo-examples/README.md)) | 0, with the proposal submitted when an example is new |
| `foundry correction --contract <key> [--open]` | Audit, zone 4; `GET /api/audits/correction`, then `POST …/pull-request` with the preview's digest | `PreviewContractCorrection`, `OpenContractCorrectionPullRequest` ([contract correction](../contract-correction/README.md)) | 0; 2 when its checks fail; 1 refused (a secondary source, a correction changed since) |
| `foundry pr --proposal <id> --repository <name> [--base main] [--forge github]` | Delivery preview; `POST /api/proposals/{id}/pull-request` | `OpenPullRequest` ([pull request delivery](../pull-request-delivery/README.md)) | 0 opened; 2 when a check blocks it (`DeliveryBlocked`); 1 on any other refusal |

Every command ends with 64 on a command line it does not accept, before anything is sent: a missing option, `--api` without its version, `workflows` without exactly one of `--from-traffic` and `--arazzo`, or no Foundry address. A Foundry instance that does not answer ends with 1.

Observed: the exit code; the lines printed:

- the HAR counts;
- each divergence with its part, location, field, rule, impact, level and proportion;
- each workflow with its correlation, its sessions and its checks;
- each Arazzo step with its example;
- the corrected findings, the target and the checks;
- the address and branch of the pull request opened.

Also observed: the files written.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Run a screen's action from the CLI | #202 AC-01, AC-02, AC-03 (E5.4) |

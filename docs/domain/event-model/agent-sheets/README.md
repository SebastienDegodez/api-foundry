# Sheets of an API for an agent

`foundry agent-doc <api>` writes one short Markdown sheet per group of operations of an API, in `docs/agents/<api>/` of the current folder. A person gives them to an agent, which then calls the API with `foundry call` without guessing an argument nor receiving a secret.

Contexts: Catalogue (queries of its own), entry points (`Foundry.Cli`, two pages of the portal). PRD: P5.4, NFR-04.

```mermaid
timeline
  title Sheets of an API for an agent
  section Query
    DescribeApi : an API : its callable operations by group, each described as « --schema » describes it
    WriteAgentSheet : a group and the command of each operation : the text of its sheet
  section Display
    Files : a sheet per group, and the ones Foundry did not write this time
    « La CLI de vos API », « Connecter un agent » : the command, to copy
```

## Describe the operations of an API by group

Context: Catalogue. Trigger: a person runs `foundry agent-doc acme-payments`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `DescribeApi` | `ApiName` |
| Reads | Gateway | the list of the operations that [`foundry call <api>`](../api-discovery/README.md) shows, asked of the Foundry instance with the person's identity | the version in force, the groups, the operations |
| Reads | Gateway | `IOperationDescriptionsGateway`, once per operation | as [the description of an operation](../operation-call/README.md) |
| Decides | Value objects | `AgentSheetNames`, `AgentSheetName` | the name of the sheet of each group, two never the same |
| Outcome | View model | `DescribedApiViewModel` | the version, each group with its sheet and its operations |

Rules:

- **The groups are those of the contract**, as `foundry call <api>` lists them. Each operation is in one sheet, the one of its group.
- **Operations without a group.** When no operation has one, a single sheet has the name of the API. When only some have one, the others are in `other-operations`.
- **Only what can be called.** An operation without `operationId`, or that no call takes (a required cookie), is in no sheet. An API without any callable operation is refused (`NoCallableOperation`), and an API without owner as a call is.
- **One state of the contract.** When another version comes into force while the operations are read, or an operation can no longer be called, the command is refused (`VersionChangedMeanwhile`) rather than mix two states.

## Write the sheet of a group

Context: Catalogue, then the entry point. Trigger: every operation of the API is described.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `WriteAgentSheet` | the API and its version, the name of the group, each operation with its command, the language |
| Outcome | Display | the text of the sheet | how to call, then per operation: its command, whether it writes, its request fields, its responses, its errors |

Rules:

- **The same facts as `--schema`.** Both come from one view model; a test compares them field by field, value by value and error by error.
- **The mock by default, writing disabled outside it.** Each sheet says so before its first operation, and each operation says whether it writes.
- **No token, no secret, no address of a recette.** The sheet is made of what the catalogue serves on the operations and nothing of the environment.
- **A text of the contract is data.** It is in a block announced « Contract text » that no text can close, as in the [agent context](../agent-context/README.md); the headings are Foundry's words and the names of the operations.
- **A name of the contract is never run.** In a command, it is quoted as an option, and replaced by `{value}` between braces when a shell would read something in it. A name with a line break or an invisible character gives no command: the sheet says that the contract is to be corrected.
- **A field without an argument of its own is said so**: a member of the items of an array, given with the whole array, or a header no call sends.
- **What Foundry does not know is said**: the responses, the errors or the texts an older instance does not give.
- **All or nothing before the first file.** Every sheet is ready before one is written, so a refusal leaves the folder as it was.
- **Running again updates.** A sheet of the same name is replaced. Another Markdown file of the folder is never deleted: the command names it, as it may be the sheet of a group that no longer exists.
- **No link is followed.** A link at a sheet or at a folder on its way is refused before anything is written, as a cloned repository would choose the file replaced.
- **Options.** `--output-directory` replaces `docs/agents`, an empty one being the current folder; `--language` chooses the language of the sheets. The exit codes are those of `foundry call`: `0`, `1` when the request is refused, `3` when the instance does not answer or the contract changed.
- **Limit.** Two APIs whose names differ only by a capital, an accent, a punctuation mark or what follows their first 60 characters share a folder, as do two names without a letter or digit of ASCII: give each its own `--output-directory`.

## Show the command on the portal

Context: entry point. Trigger: a person opens « La CLI de vos API » or « Connecter un agent ».

Rules:

- **On « La CLI de vos API »**, the command names the API chosen.
- **On « Connecter un agent »**, it names an API of the catalogue the CLI can call, the first with reviewed examples, else the first. Without one, or when the catalogue cannot be read, the command is left out and the rest of the page stays.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Describe the operations of an API by group | #1063 AC-01, AC-05 |
| Write the sheet of a group | #1063 AC-02, AC-03, AC-04 |
| Show the command on the portal | #1063 AC-06 |

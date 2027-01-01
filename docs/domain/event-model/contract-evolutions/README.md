# Evolutions of a contract proposed by an agent

An agent whose code needs a field or a value the contract does not have must not invent it (P2.4). To say exactly what it would change, it
starts from the very words of the contract, which it reads part by part.

Context: [Catalogue](../catalogue.md). Entry point: API Foundry MCP.

```mermaid
timeline
  title Evolutions of a contract proposed by an agent
  section Read Model
    ContractText : a part of the contract in force, without its comments
```

## Read the text of a contract

Trigger: an agent connected by a person calls the tool `get_contract_text` of API Foundry MCP, which reads
`GET /api/portal/apis/{name}/contract-text` with the person's own token.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Tool | `get_contract_text` (CustomTools artifact of `deploy/mcp/configuration`) | `api: text`, required; `containing: text`; `from: line` |
| Reads | Query | `ReadContractText` | `Api: ApiName`, `Asked: ExcerptAsked` |
| Outcome | Read Model | `ContractTextViewModel` | the API and its version in force, the lines read among all those of the contract, the lines that contain the word, the text |

Rules:

- **As its team wrote it.** The text is the one Microcks imported, lines, spaces and quotes included: a passage copied from it is found in that contract.
- **Without what the team wrote for itself.** A comment often names a person, a doubt or an internal address. It is never given: `#…` stands where it
  was, so that the agent knows its passage crosses one. The port `IUncommentedContracts` tells a comment from a `#` in a text; a contract it cannot read, or too long for Foundry to read, is not given.
- **Part by part.** An answer holds at most 400 lines and 40,000 characters. With a word, it starts ten lines before the first line that contains it, and
  names the first 50. A single line longer than that is cut: its rest is not read.
- **The rights of the page.** An API the person does not see answers as one that does not exist, and so does an API private to another team than the one
  the agent was given to, even when the person is of both. Only a REST or an Events API has a text to read: its
  contract is an OpenAPI or an AsyncAPI document.
- **The version in force.** Never the one a pull request proposes.

Refusals: `ApiNotInCatalogue` (404), `ApiWithoutOwner` (403), `NotAnInternalUser` (403), `ContractOnlyProposed` (409), `ContractTextNotOffered` (422), `CatalogueContractUnavailable` (503).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read the text of a contract | #550, what the agent needs to propose: `contract-text.feature` |

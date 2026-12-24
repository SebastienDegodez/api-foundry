The pipeline (`azure-pipelines.yml`), which API Foundry created in this project, runs both on every push on the default branch.
On a pull request, Azure DevOps starts it only when a branch policy asks for it (build validation): API Foundry ran it once, on
the pull request that initialised this repository. Publishing the package is left to the team.

Its check « Code généré intact » has Kiota generate the client again from `contract/{{ContractFile}}`, without API Foundry, and
fails when `{{Generated}}/` or its `kiota-lock.json` differs, naming each file: put your own code in
`{{Custom}}/`. The contract and the version of Kiota change with a regeneration by API Foundry: what Kiota
reads of the contract, or its version, changed alone makes the check fail and name `kiota-lock.json`.

.NET (`global.json`) and Kiota (`.config/dotnet-tools.json`) are pinned to the versions API Foundry used. Only a
regeneration by API Foundry changes the version of Kiota. This pipeline does not regenerate the client.

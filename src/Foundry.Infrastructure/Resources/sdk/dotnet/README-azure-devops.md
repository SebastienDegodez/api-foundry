The pipeline (`azure-pipelines.yml`), which API Foundry created in this project, runs both on every push on the default branch and on the branch of a regeneration.
On a pull request, Azure DevOps starts it only when a branch policy asks for it (build validation): API Foundry ran it once, on
the pull request that initialised this repository. Publishing the package is left to the team.

Its check « Code généré intact » has Kiota generate the client again from `contract/{{ContractFile}}`, without API Foundry, and
fails when `{{Generated}}/` or its `kiota-lock.json` differs, naming each file: put your own code in
`{{Custom}}/`. The contract and the version of Kiota change with a regeneration by API Foundry: what Kiota
reads of the contract, or its version, changed alone makes the check fail and name `kiota-lock.json`.

.NET (`global.json`) and Kiota (`.config/dotnet-tools.json`) are pinned to the versions API Foundry used. Only a
regeneration by API Foundry changes the version of Kiota.

## Regenerate

When a new contract of {{Api|line}} is in force, API Foundry runs `azure-pipelines-regenerate.yml`, whose pipeline it created too, and
which also checks every night that no run was lost. It opens one pull request, or updates the one still open, keeping the commits you
put on it: the generated code, the contract and `.foundry/manifest.json` change, then the `<Version>` of the project and its entry in
`CHANGELOG.md`, nothing else, and the pipeline above runs on its branch. A pull request you abandon is not opened again by the nightly
check for the same version.

The version and the entry are deduced from every change between the contract of the default branch and the one in force: a pull
request updated for a newer contract is never raised twice. What you write on its branch stays: another version, unless a later
contract calls for a higher one or it is below the one of the default branch, and your own lines of the changelog, in the section
where you put them. Keep the line « Contrat … » as it is: the next run finds its entry by it. A section `## [Unreleased]` stays first.

If you would rather manage the version elsewhere, take `<Version>` out of the project once it comes from `Directory.Build.props` or
`Directory.Build.targets`, a file the project imports, a condition, an expression, or MinVer, Nerdbank.GitVersioning or
GitVersion.MsBuild: the changelog then says which number to raise and the project is left as it is.

The pipeline runs what the default branch holds, never the branch of the pull request. It proves who it is with the OIDC token
Azure DevOps signs for it: no secret to keep. It needs:

- the rights « Contribute », « Create branch » and « Contribute to pull requests » on this repository for the build identity of the
  project, `<project> Build Service (<organization>)` (Project settings > Repositories > Security). Without them the run fails and
  names them, and the one of the next night tries again;
- the organization declared in API Foundry by its administrator, among the trusted forges;
- the public address of API Foundry, `FOUNDRY_URL` at the top of the file, when it changes, and the default branch under
  `schedules:` when it is neither `main` nor `master`.

Protect the default branch with a branch policy: any pipeline of this repository that runs on it reads the contract.

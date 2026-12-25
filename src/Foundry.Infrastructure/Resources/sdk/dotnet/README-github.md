The CI (`.github/workflows/ci.yml`) runs both on every pull request. Publishing the package is left to the team.

Its check « Code généré intact » has Kiota generate the client again from `contract/{{ContractFile}}`, without API Foundry, and
fails when `{{Generated}}/` or its `kiota-lock.json` differs, naming each file: put your own code in
`{{Custom}}/`. The contract and the version of Kiota change with a regeneration by API Foundry: what Kiota
reads of the contract, or its version, changed alone makes the check fail and name `kiota-lock.json`.

.NET (`global.json`) and Kiota (`.config/dotnet-tools.json`) are pinned to the versions API Foundry used. Only a
regeneration by API Foundry changes the version of Kiota: Dependabot never proposes it. Dependabot proposes the next versions
of the packages and of the actions, the packages `Microsoft.Kiota.*` together and never to a new major version, which goes with
a regeneration.

## Regenerate

When a new contract of {{Api|line}} is in force, API Foundry starts `.github/workflows/regenerate.yml`, which also checks every
night that no start was lost. It opens one pull request, or updates the one still open, keeping the commits you put on it: the
generated code, the contract and `.foundry/manifest.json` change, then the `<Version>` of the project and its entry in
`CHANGELOG.md`, nothing else, and the CI runs on it. A pull request you close
without merging is not opened again by the nightly check for the same version.

The version and the entry are deduced from every change between the contract of the default branch and the one in force: a pull
request updated for a newer contract is never raised twice. What you write on its branch stays: another version, unless a later
contract calls for a higher one, and your own lines of the changelog. If you would rather manage the version elsewhere
(`Directory.Build.props`, a condition, MinVer), take `<Version>` out of the project for a property of your own: the changelog then says
which number to raise and the project is left as it is.

The workflow runs what the default branch holds, its versions of .NET and of Kiota included, never the branch of the pull
request. A run that failed or was stopped is made good by the next one: start it again by hand, or wait for the night.

The workflow proves who it is with the OIDC token GitHub signs for it: no secret to keep. It needs two things of the settings of
the repository:

- Actions > General: « Allow GitHub Actions to create and approve pull requests »;
- the variables `FOUNDRY_URL` (the public address of API Foundry) and `FOUNDRY_CLI_VERSION`, when they differ from the ones
  written in the workflow.

By hand, with the `foundry` command line, the Kiota of `.config/dotnet-tools.json` in the PATH and your own token:
`foundry client generate <api> --project`, the API named in the manifest.

<!-- markdownlint-disable-file -->
# Implementation plan: merge into the API's examples file and report for a machine (#624)

| Group | Scenarios | Rule | Enters through | Production code it needs | Test-plan rows |
|---|---|---|---|---|---|
| 1 | S1–S6 | an example is new when no APIExamples file of the API (same metadata name and version) names it for its operation; the merge adds its lines, changing none | `PlanExamplesMerge` | Domain `NamedExample`, `HeldExample`, `NamedExamplesFile`, `HeldExamples`, `ExamplesMerge`, `RestContract.DeclaredStatuses`; Application `PlanExamplesMergeUseCase`, `IApiExamplesFolderGateway`, `IApiExamplesText`; Infrastructure `YamlApiExamplesText`, `ApiExamplesLayout`, `FileSystemApiExamplesFolder` | S1–S6, HeldExamples, YamlApiExamplesText |

Entry point (Cli): `GenerateCommand` sequences the pipeline, then `PlanExamplesMerge`; writes the merged file, maps exit code 3, writes the JSON report (`JsonReport`, source-generated context) and prints its schema (`--report-schema`, embedded from `schemas/`).

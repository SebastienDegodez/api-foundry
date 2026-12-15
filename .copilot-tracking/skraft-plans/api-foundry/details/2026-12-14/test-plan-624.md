<!-- markdownlint-disable-file -->
# Test plan: merge into the API's examples file and report for a machine (#624)

## Scenarios

| # | Scenario | Component | Tags |
|---|---|---|---|
| S1 | S1_Karim fusionne la génération sans écraser le nominal corrigé à la main | foundry | @walking-skeleton @happy-path @AC-01 |
| S2 | S2_Un exemple qu'un autre fichier d'exemples de l'API nomme déjà n'est pas ajouté | foundry | @edge-case @AC-02 |
| S3 | S3_Rien de nouveau, le fichier d'exemples n'est pas réécrit | foundry | @edge-case @AC-03 |
| S4 | S4_Le fichier d'exemples absent est créé avec les métadonnées APIExamples du contrat | foundry | @happy-path @AC-04 |
| S5 | S5_Le rapport pour la machine donne par opération les statuts déclarés, les exemples existants et les nouveaux | foundry | @happy-path @AC-05 |
| S6 | S6_Foundry fusionne la génération des API du POC comme le toolkit | foundry | @happy-path @AC-06 |

## Coverage matrix

| Scenario | Use Case Boundary | Layer | Double Type | Extraction Reason | Priority |
|---|---|---|---|---|---|
| Walking skeleton of S1 | foundry generate --merge-into | Entry point | real CLI, real adapters, file system in a temp folder | — | P1 |
| S1–S6 | PlanExamplesMerge | Application | in-memory API folder, real YamlApiExamplesText, real OpenApiContractReader | — | P1 |
| Exit code 3, file untouched; JSON report against the published schema; text report unchanged; --report-schema alone; failed check; refusals | foundry generate | Entry point | real CLI | — | P1 |
| HeldExamples — Q3 identity filter, one name per operation, first holder, per-operation split | HeldExamples | Domain | none | branch_unreachable_via_AC | P2 |
| YamlApiExamplesText — indentation shift, empty or missing operations, refusals, non-APIExamples text | YamlApiExamplesText | Infrastructure | none | — | P2 |

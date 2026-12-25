# 1 · Examples from a feature

Claims API 1.0 is in Microcks without a single example. The claims team writes its scenarios in Gherkin; Foundry turns
each row of their Examples into a named example of the contract, ready for Microcks to serve.

```bash
bash samples/docker-compose/walkthroughs/1-examples-from-a-feature/play.sh
```

| File | What it is |
| --- | --- |
| [`../../contracts/claims-api-1.0.yaml`](../../contracts/claims-api-1.0.yaml) | Declare, read and close a claim; imported in Microcks at start |
| [`claims.feature`](claims.feature) | Three scenarios, one per operation, tagged `@operation:POST_/claims`… |

| Step | Do | See |
| --- | --- | --- |
| 1 | The script starts the stack | API Foundry answers on http://localhost:8084 |
| 2 | Read the contract | Three operations; Microcks holds Claims API 1.0 |
| 3 | Read `claims.feature` | Each scenario names its operation with a tag; each row of Examples is one example |
| 4 | The script checks the scenarios | 3 scenarios, each linked to an operation of the contract |
| 5 | Sign in as `karim`. **Generate** › 1 · What to build: **Examples from a contract**. 1 · Contract: Claims API, imported in Microcks. 2 · Scenarios: drop `claims.feature`. **Generate examples** | The proposal opens in **Review** |
| 6 | Read the **Review** | 5 examples, one per row: `declarer-un-sinistre-1` to `3`, `consulter-un-sinistre-1`, `clore-un-sinistre-1`. Each value says where it comes from: the Gherkin cell, the contract, or a generator |
| 7 | **Accept** the examples (or reject one, saying why), then **Preview** | The checks run before anything leaves Foundry. **Approve**, then **Download ZIP**: the APIExamples to import into Microcks |

The tutorial journey **Deliver examples from a contract** shows the same path in the page.

## Why there is no `kind` column

A value comes first from the contract (its `example`, `enum` or `format`), then from the Gherkin Examples (PRD §9). The
contract enumerates `kind`, `outcome` and `status`: a Gherkin cell would not change them, so the feature leaves them
out. The examples take the first value of each enumeration.

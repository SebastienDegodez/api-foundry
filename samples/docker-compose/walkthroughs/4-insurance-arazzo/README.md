# 4 · Discover the Arazzo workflows

Underwriting cases is the API advisors use to underwrite a company's insurance: open a case, wait for the data review,
validate the data, wait for the suggestion, decide. Each advisor session carries an `x-correlation-id` header. Foundry
groups the calls of a session and turns the journey most sessions follow into an Arazzo 1.1 workflow, on the operations
and named examples of the contract.

```bash
bash samples/docker-compose/walkthroughs/4-insurance-arazzo/play.sh
```

| File | What it is |
| --- | --- |
| [`../../contracts/underwriting-cases-1.0.0.yaml`](../../contracts/underwriting-cases-1.0.0.yaml) | The contract: five operations, links on `caseId`, named examples of one case (UW-1002, Atelier Mécanique Durand) |
| [`../../underwriting/`](../../underwriting/) | The service (.NET), its cases in memory; it sends its spans straight to Foundry with `claims-team`'s token |
| [`../../underwriting/advisor.sh`](../../underwriting/advisor.sh) | The advisors' navigation, the same calls each run |

| Step | Do | See |
| --- | --- | --- |
| 1 | The script starts the stack (profiles `demo` and `insurance`) and restarts Foundry's API | No traffic kept yet |
| 2 | Read the contract | The links say that `caseId` comes from the 202 of `createUnderwritingCase` |
| 3 | The script builds and starts the underwriting service | `underwriting-cases` binds to the contract by name |
| 4 | The script replays the advisors | Two rounds of five companies; an unknown company skips the data review; one advisor forgets to acknowledge the reasons (400) |
| 5 | Sign in as `karim`. **Workflows** › **Build from traffic**. Contract (OpenAPI): the file above. Correlation header: `x-correlation-id`, without the `trace_id` fallback. **Build the workflows from traffic** | One workflow of five steps from 8 sessions; the variant create → read → decide from 2 sessions; every check passed |
| 6 | **Download .arazzo.yaml** | The polls of a case collapse into one step; `caseId` flows from the first step to every later one |
| 7 | Compare with `underwriting.arazzo.yaml` of arazzo-insurance-demo (`ARAZZO_DEMO=<its folder>` prints its steps) | `advisorValidatesThenDecides` has the same five steps; the variant is `unknownCustomerNeedsNoAnalysis` |

The traffic finds the journeys; the hand adds what traffic cannot show: retries while a case is not ready, success
criteria on its status, and the error workflows (only 2xx calls are read).

The tutorial journey **Chain operations with Arazzo** shows the same path in the page.

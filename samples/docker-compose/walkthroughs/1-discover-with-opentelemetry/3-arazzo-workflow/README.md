# 1.3 · Discover Arazzo

Arazzo describes how the operations of an API follow one another. Insurance advisors use Underwriting cases: open a
case, validate its data, decide. Foundry finds this journey in the traffic and writes it as an Arazzo workflow.

```bash
bash samples/docker-compose/walkthroughs/1-discover-with-opentelemetry/3-arazzo-workflow/play.sh
```

## 1. Start the stack

The script restarts Foundry's API: no traffic kept yet.

## 2. Read the contract

[underwriting-cases-1.0.0.yaml](../../../contracts/underwriting-cases-1.0.0.yaml) has four operations. Its links say
that `caseId` comes from the answer of `createUnderwritingCase`. Its named examples tell one case, UW-1002.

## 3. Start the underwriting service

A small .NET service that implements the contract. It sends its traces straight to Foundry.

## 4. Let the advisors work

[advisor.sh](../../../underwriting/advisor.sh) plays two rounds of five companies. Each session carries its own
`x-correlation-id` header: Foundry uses it to group the calls. An unknown company skips the data review.

## 5. Build the workflow

Sign in as `karim` (password `karim-password`), open **Workflows** and choose **Build from traffic**.

- **Contract (OpenAPI)**: the file of step 2.
- **Correlation header**: `x-correlation-id`.
- Untick **Fall back to trace_id when the header is missing**.

Click **Build the workflows from traffic**. You see one workflow of five steps, found in 8 sessions, and a shorter
variant found in 2 sessions.

## 6. Download it

Click **Preview**, then **Download .arazzo.yaml**. Repeated reads of a case became one step, and `caseId` flows from the
first step to the others.

## Good to know

- The traffic finds the journey. A person still adds what traffic cannot show: retries, success criteria, error paths.
- The same API has a workflow written by hand in the project `arazzo-insurance-demo`: its five steps are the same.
- **Tutorial** › **Chain operations with Arazzo** shows the same path in the page.

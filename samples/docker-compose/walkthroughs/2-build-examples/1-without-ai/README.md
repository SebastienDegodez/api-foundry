# 2.1 · Build examples without AI

Claims API is in Microcks without a single example. The claims team writes its scenarios in Gherkin: Foundry turns each
row of their tables into a named example of the API. No AI is used.

```bash
bash samples/docker-compose/walkthroughs/2-build-examples/1-without-ai/play.sh
```

## 1. Start the stack

The script starts Foundry, Keycloak and Microcks if they are not up.

## 2. Read the contract

[claims-api-1.0.yaml](../../../contracts/claims-api-1.0.yaml) has three operations: declare a claim, read it, close it.
It has constraints, but no example.

## 3. Read the scenarios

In [claims.feature](claims.feature), a tag names the operation of each scenario. Each row of a table is one example,
each column gives its value to the field of the same name.

## 4. Generate

Sign in as `karim` (password `karim-password`) and open **Generate**. Keep **Examples from a contract**. In the list
**API imported in Microcks**, choose `Claims API 1.0`. Drop `claims.feature` under the scenarios, then click
**Generate examples**.

## 5. Read the review

You see five examples, one per row. Each value says where it comes from: `gherkin` for a cell of the table, `contract`
for an enumerated field, `generator` for the rest.

## 6. Decide

Click **Accept** on each example, or **Reject** one and say why. **Preview** runs the checks. Then **Approve** and
**Download ZIP**: Microcks can import these examples.

## Good to know

- The contract has the last word: `kind`, `outcome` and `status` are enumerated, so the scenarios leave them out.
- **Tutorial** › **Deliver examples from a contract** shows the same path in the page.

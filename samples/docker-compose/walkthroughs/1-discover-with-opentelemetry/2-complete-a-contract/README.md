# 1.2 · Complete an existing contract

This time Greenhouse has a contract, written before its last changes. The traffic shows what the contract does not say.
For each gap the team decides who is right, and Foundry writes the update.

```bash
bash samples/docker-compose/walkthroughs/1-discover-with-opentelemetry/2-complete-a-contract/play.sh
```

## 1. Start the stack

The script restarts Foundry's API: no traffic kept yet.

## 2. Read the contract as it stands

[greenhouse-api-1.0.yaml](../../../contracts/greenhouse-api-1.0.yaml) has three operations, the statuses `seedling`,
`growing` and `ready`, and a required species. No waterings, no `moisture`, no 404.

## 3. Send calls to the service

Greenhouse starts under the name `greenhouse-api`: Foundry binds its traffic to the contract Greenhouse API by name.

## 4. See what the contract does not say

Sign in as `nadia` and open **Quality**, type **Traffic**. The field `moisture` and the 404 are not declared. Two gaps wait
for a decision: `status` outside its enumeration, `species` outside its type. Beside the findings, the
tab **Traffic coverage** lists `POST /plants/{plantId}/waterings`, which the contract ignores.

## 5. Decide who is right

Click **Examine** on `GET /plants/{id}`. In the list **Divergence**, choose `200 · species` first: a fern has none, yet
the contract requires one. Click **The implementation looks wrong**, then **Propose the Microcks test**. Then choose
`200 · status` (`flowering`): click **The contract is outdated**, then **Create PR on git**.

## 6. Read the update

The diff adds `flowering` to the enumeration and every check passed. This contract comes from Microcks, not from a git
repository, so there is no pull request to open: **Download fixed contract** gives the file.

## Good to know

- Only a decision changes a line: `moisture` and the 404 change nothing. For the waterings, **Propose the addition**
  gives the snippet to add.
- A decision stays: on a second run it is already taken. `demo.sh reset` forgets it.
- **Tutorial** › **Discover what the contract does not say** shows the same path in the page.

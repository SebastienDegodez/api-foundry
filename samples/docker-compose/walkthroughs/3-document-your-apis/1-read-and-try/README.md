# 3.1 · Read an API and try it

A developer needs Underwriting cases and has never seen it. The portal gives one page per API: its operations, its
examples reviewed by the team, a try on the mock, and the same content for an AI agent.

```bash
bash samples/docker-compose/walkthroughs/3-document-your-apis/1-read-and-try/play.sh
```

## 1. Start the stack

The script starts Foundry, Keycloak and Microcks if they are not up.

## 2. Find the API

Sign in as `karim` (password `karim-password`) and open **Catalogue**. Each card tells the type of the API, its team and its
version. Open the card `Underwriting cases`. Its tab **Quality** says what its contract is worth.

## 3. Read an operation

Click `POST /underwriting-cases`. You see its fields with their rules, then **Reviewed and delivered examples**: a
request and its answer, with who reviewed them. The page is made from the contract; nobody writes it by hand.

## 4. Try it on the mock

On the right, click **Try**. The panel **Try on the mock** opens with the example `atelier-durand`. Click **Try** in the
panel: the mock answers 202 with the case UW-1002. No real system is called.

## 5. Give it to an agent

Click **Copy the context for an agent**: the operation, its rules, its examples and the address of the mock, in
Markdown. Under **Connect an agent** › **See what the agent can do**, the link to `llms.txt` lists every API for an agent.

## Good to know

- The reviewed examples of this API are [sample data](../../../delivered-examples/underwriting-cases.jsonl): in real
  life they appear when the team merges a pull request opened from **Examples** › **Review**.
- After journey 1, the tab **Quality** of the API also shows the traffic of the advisors.
- **Tutorial** › **Discover an API** shows the same path in the page.

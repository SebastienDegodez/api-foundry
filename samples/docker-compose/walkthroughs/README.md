# Three journeys through API Foundry

*[En français](README.fr.md)*

Play them in this order, one small piece at a time.

| Journey | Piece | What it shows |
| --- | --- | --- |
| 1 · Discover your APIs with OpenTelemetry | [1.1 A contract from the traffic](1-discover-with-opentelemetry/1-contract-from-traffic/README.md) | A service without contract gets one |
| | [1.2 Complete an existing contract](1-discover-with-opentelemetry/2-complete-a-contract/README.md) | The gaps between a contract and its traffic, a decision per gap |
| | [1.3 Discover Arazzo](1-discover-with-opentelemetry/3-arazzo-workflow/README.md) | A business journey found in the calls, written as a workflow |
| | [1.4 The examples of a GraphQL API](1-discover-with-opentelemetry/4-graphql-examples/README.md) | The calls of a GraphQL API become its examples, one per case |
| 2 · Build API examples | [2.1 Without AI](2-build-examples/1-without-ai/README.md) | Gherkin scenarios become examples |
| | [2.2 With AI](2-build-examples/2-with-ai/README.md) | The AI fills a gap, a person reviews it |
| 3 · Document your APIs | [3.1 Read an API and try it](3-document-your-apis/1-read-and-try/README.md) | One page per API, its examples, a try on the mock |
| | [3.2 Generate the client of an API](3-document-your-apis/2-generate-a-client/README.md) | The .NET client in one command |

## Give a demo

```bash
bash samples/docker-compose/demo.sh reset   # before each demo: everything as new
bash samples/docker-compose/demo.sh 1       # journey 1, 2 or 3; add fr for French
```

Each step prints what to do, opens the screen, checks what you should see, then waits for Enter. Reset once well before the
first demo: it builds every image, which takes a few minutes the first time.

## Good to know

- Needs Docker with a recent Docker Compose, `curl` and `jq`. One piece alone: run its `play.sh`.
- Users: `nadia`, `karim` or `ada` (administrator), password `<name>-password`. The language is in the account menu, at the end of the top bar.
- `q` stops a script. `OPEN=0` keeps the browser closed. `AUTO=1` plays everything without waiting.
- The pieces of journey 1 restart Foundry's API: the traffic it keeps lives in memory.
- No git forge is simulated: where the page would open a pull request, you download the file.
- Port 8090 or 8091 taken? The next free one is used (`GREENHOUSE_PORT`, `UNDERWRITING_PORT` to choose).

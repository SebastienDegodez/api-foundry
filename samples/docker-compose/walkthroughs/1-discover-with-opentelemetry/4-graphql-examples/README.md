# 1.4 · The examples of a GraphQL API

Claims graph is a GraphQL API: one address, and each client asks for its own fields. Foundry finds in the traces the query,
its arguments and the answer, and proposes one example per case.

```bash
bash samples/docker-compose/walkthroughs/1-discover-with-opentelemetry/4-graphql-examples/play.sh
```

## 1. Start the stack

The script restarts Foundry's API: no traffic kept yet.

## 2. Read the schema

[claims-graph-1.0.0.graphql](../../../contracts/claims-graph-1.0.0.graphql) is in Microcks, with its queries and its mutation.

## 3. Send the recorded calls

[claims-graph-session.otlp.json](../../../traffic/claims-graph-session.otlp.json) holds seven calls, as the service
`claims-graph` would send them: four claims read, one declared twice, and one call sent without the body of its request.

## 4. See the candidates

Sign in as `karim` (password `karim-password`) and open **Settings** › **Sources**. Claims graph has five candidates on two
operations. Below them, one call was not read: the page says why, and which attributes to send.

## 5. Review the examples

Click **Open candidates**. A decided claim, a declared one, a claim that does not exist (`null`), a claim refused
(`FORBIDDEN`), and a mutation: **Accept** each one, then deliver them as those of a REST API.

## What your service must send

Two attributes on the span of `POST /graphql`. The query and its variables are in the first one:

```text
http.request.body.content   {"query":"query($n: String) { claim(number: $n) { number status } }","variables":{"n":"CLM-2026-0011"}}
http.response.body.content  {"data":{"claim":{"number":"CLM-2026-0011","status":"DECIDED"}}}
```

- OpenTelemetry does not record the bodies by itself: the service writes them, as [BodyCapture.cs](../../../greenhouse/BodyCapture.cs) does.
- The service masks its sensitive values before it sends them.
- Foundry never copies the query of a client: it writes that of the example from the schema.

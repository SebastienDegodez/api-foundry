# Agent context

From the page of an operation, a person copies its context for an agent in one click: the same page, written in Markdown, that the agent also reads at its own address. The Markdown says what the page says and nothing more: the card of the API, the date of its last verification and « ancienne » strictly beyond the staleness threshold of the instance, the address of its mock, the operation, the fields of its request with their type and the rules of the contract, written with the words of the page in the language asked, and its examples reviewed and delivered. Each text that comes from the contract sits in a fenced code block announced « Texte du contrat », whose fence outlasts any run of backticks the text holds: a contract cannot write a heading, a link or an instruction for the agent outside it. Nothing private to a team and no value of the traffic is in it, since the page holds none.

Contexts: Catalogue (read only), entry point. PRD: FR-201 (each operation in Markdown, same content as its page), FR-206 (the button that copies it), NFR-02, NFR-03, NFR-05 (one source; a test checks the page and the Markdown agree).

```mermaid
timeline
  title Agent context
  section Query
    ReadApiOperation : the page of the operation, as the last pass kept it (unchanged)
    WriteOperationContext : that page written in Markdown, in a language
  section Read Model
    ApiOperationViewModel : the one document of the page
    Markdown : text/markdown, the context of the operation for an agent
```

## Write the context of an operation

Context: Catalogue. Trigger: a signed-in person or their agent reads `GET /api/portal/apis/{name}/operations/{operation}/context.md`, or clicks « Copier le contexte pour un agent » on the page of the operation, which reads the same address in the person's language; no team space is asked, as for the page. The entry point reads the page (`ReadApiOperation`), then hands it to `WriteOperationContext`: no use case calls another, and the Markdown never reads anything the page did not.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ReadApiOperation` (unchanged) | `Api: ApiName`, `Operation: text`; refusals `ApiNotInCatalogue`, `OperationNotFound` (404), as the page |
| Trigger | Query | `WriteOperationContext` (new) | `Page: ApiOperationViewModel`, `Language: Language` (from `Accept-Language`) |
| Reads | Port | `IOperationContextWording` (new; adapter `MessagesOperationContextWording`, the message files) | the labels of the page (`ui.operations.*`) and those of the Markdown alone (`operation.context.*`) in the language |
| Outcome | Read Model | Markdown (`text/markdown; charset=utf-8`) | the title and preamble; « API »: the name and the card; « vérifié le 2026-12-09 10:20 UTC » (« · ancienne » once stale); « 12 opérations observées sur 14 · comptes du … UTC · vu il y a 2 h » once the traffic is counted; the address of the mock, or « no mock »; the operation (its name, its key when it differs, its group); the traffic of the operation (« 1 284 appels observés · comptes du … UTC », or « opération non observée »); one block per field (« Champ : amount », « Type : entier en centimes », « Règle : requis · de 1 à 99 999 999 », and, once the operation was observed, « Vu dans le trafic : 1 102 sur 1 284 appels » or « non compté »); the examples reviewed and delivered, then apart those of the team's rule |

Rules:

- **One source.** The Markdown writes the document the page reads, at the same instant: a contract published reaches both with the same pass, never one without the other; a field the page gains reaches the Markdown when the use case writes it.
- **The words of the page.** The same labels, the same order, the same numbers grouped as the language groups them; only the hours differ: the page writes the person's time, the Markdown UTC, said so.
- **A text of the contract stays in its block.** Names, keys, groups, fields, types, rules, examples and the address of the mock (it carries the name of the API) are written in fenced code blocks, each announced « Texte du contrat », the fence one backtick longer than the longest run the block holds, three at least; every line break of a text stays inside.
- **Nothing else.** No other operation of the API, no value of the traffic, nothing of a team space.

Observed: `GET /api/portal/apis/acme-payments/operations/refunds.create/context.md` in French gives, in blocks « Texte du contrat », « acme-payments », « payments-team · version 2.3.0 », « refunds.create », « POST /refunds », « remboursements » and the four fields of the page, then « vérifié le 2026-12-09 10:20 UTC » outside them; the page of refunds.create shows « Copier le contexte pour un agent », and after the click « Contexte copié » with that Markdown in the clipboard.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Write the context of an operation | #546 AC-01 (the button copies the Markdown read at its address), AC-02 (same content as the page), AC-03 (date and « ancienne », seven days strictly), AC-04 (nothing private, no value of the traffic), AC-05 (a change of the contract on the page and in the Markdown alike, test of coherence), AC-06 (a text of the contract never leaves its block), AC-maquette (the dark card « Pour votre agent IA » of the right column, under the card of the API and the mock, holds the button); #541 (the calls of recette traffic, written as the page says them, Q2 of #546) |

# Masks on an API for its partners

The owner team of an API masks an operation of it, one of its fields or one of its examples from every partner company, or
lifts the mask, by a decision traced as an opening is. The view the partners read is written without what is masked: no
page, no Markdown, no index, no search shows it, and a masked operation answers exactly as one that exists nowhere. The
internal view does not change, and nobody writes a second contract (FR-602, NFR-07, principle 7).

Contexts: [Catalogue](../catalogue.md), which keeps the masks in the journal of the openings
([Openings of an API to partner companies](../partner-openings/README.md)) and applies them where it writes the open part
of an API ([Open part of an API at the partner portal](../partner-content/README.md)) and the « public » view
([API visibility](../api-visibility/README.md)); Contract governance, which describes the fields of the responses of a
contract beside those of its requests ([Operation page](../operation-page/README.md)). PRD: FR-602, FR-106, NFR-07.

```mermaid
timeline
  title Masks on an API for its partners
  section Command
    DecidePartnerMask : a member of the owner team masks a part of the API from the partners, or lifts the mask
    ProjectPartnerCatalogues : the view of each company, written without what is masked
    ProjectPublicCatalogue : the « public » view, written without what is masked
  section Query
    ReadPartnerOpenings : what is masked, what may still be, and the journal, in the « Partenaires » tab
    ListTeamPartnerDecisions : the masks in the decision journal of the team
    SearchPartnerCatalogue : the names a partner may find
  section Read Model
    PartnerMaskDecisions : the journal of the masks, the last decision about a part of an API decides
```

## Mask a part of an API, or lift the mask

Context: Catalogue. Trigger: a person of the owner team chooses an operation, then the whole of it, one of its fields or
one of its examples, and « Masquer aux partenaires », or « Lever le masque de … », in the « Partenaires » tab of the page
of an API (`PUT /api/portal/apis/{name}/partner-masks`, `{ operation, field: { place, status, path } | example, masked }`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DecidePartnerMask` | `Id: PartnerDecisionId`, `Api: ApiName`, `Part: MaskedPart` (`MaskedOperation`, `MaskedField` (`Field: FieldSpot`) or `MaskedExample`, each with its `Operation: OperationKey`), `Kind: PartnerMaskKind` (masking or lifting), `By: PartnerDecider` |
| Reads | Port | `IUserAuthorization.TeamSpaces` | the teams of the caller |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IKeptApiOperationsGateway.Read` | the owner of the API, its examples and its operations: `MaskableContract` |
| Reads | Gateway | `IPartnerDecisionJournalGateway.ReadMasks` | `PartnerMaskDecisions` |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `IPartnerDecisionJournalGateway.Record` | `PartnerMaskDecision`: the move, the mask (`PartnerMask`: the part and the `operationId` of its operation) and its `PartnerDecisionTrace`; one line `masking` or `lifting` beside the lines `opening` and `closing`, in the same file or the same table |
| Refusal | Exception | `PartnerOpeningReservedToOwnerTeam` (403) | `[api]`, as for an opening |
| Refusal | Exception | `PartnerMaskTargetUnknown` (404) | `[operation]`: the contract in force holds no such operation, field or example |
| Refusal | Exception | `PartnerMaskRequiredField` (422) | `[field, operation]`: a request requires the field |
| Refusal | Exception | `MalformedRequest` (400) | the body names no operation, no move, or both a field and an example |

Rules:

- **For every partner (Q1).** A mask holds for every company the API is opened to, now or later; it may be put before the
  first opening.
- **Never a field a request requires (Q2).** A partner could no longer call the operation, nor know why. A field required
  inside an optional object is refused too: the object may be masked whole.
- **What a field holds goes with it.** Masking `customer` masks `customer.email`, masking `lines` masks `lines[].sku`, at
  its place: the request, or the response of one status.
- **Lifted as it is put (Q3).** A mask is lifted whatever the contract became. Masking what is masked, or lifting what is
  not, traces nothing; two people who decide the same at once are one decision, the first traced.
- **It outlives the versions.** A mask follows its operation by its verb and path, whatever the names of the parameters
  of the path, or by its `operationId`. Its standing on the contract in force is told to the company alone: it hides its
  part; it is `absent`, its part being gone, and hides nothing; or it is `required`, a new version requiring the field in a
  request: the field stays masked, and the partners are told nothing.
- **At once (Q4).** The entry point writes the views again before it answers; each later pass writes them again without
  what is masked, so that the bound of five minutes holds even if that writing fails.

## Write the views without what is masked

Context: Catalogue. Trigger: each pass of `ProjectPartnerCatalogues` and of `ProjectPublicCatalogue`, and each decision.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Gateway | `IKeptPartnerDecisionsGateway.ReadMasks` | `PartnerMasks`: those of the API in force |
| Domain | Value object | `MaskedNames` | the names of the operations and of the fields hidden, but those a partner still reads |
| State change | Read Model | `PartnerView`, `PublicCatalogueView` | the operations, the fields and the examples left, and the texts that tell nothing hidden |

Rules:

- **Written without, never filtered at the reading.** The document of a company holds nothing of what is masked; the page,
  the Markdown, the index and the search read nothing else.
- **A text that names it is left out whole.** The description of the API or of an operation, a group, or an example whose
  name writes the name of a masked operation (its `operationId`, its verb and path, its path), of a masked field or of a
  field only a masked operation holds, is not shown: cutting a part of it would tell that something was. A name still
  visible to the partner in that place tells nothing. The meaning of a prose that names nothing is not judged.
- **Nothing of a response, nor of a payload.** The fields of the responses are kept so that they can be masked, never
  written in a view for the partners; no payload of an example is either. A story that shows one to a partner removes
  each masked member from it, and does not show an example it cannot read.
- **The « public » view too (A5.2).** A person of a partner company who is not signed in reads it as anyone does.

What a partner reaches, and where each stands:

| Surface | What becomes of a mask |
| --- | --- |
| Page of an API and of an operation, `GET /api/partner/apis/…` | written without it; a masked operation is `PageNotFound`, as one that exists nowhere |
| Markdown and index, `…/operations/{operation}.md`, `GET /api/partner/llms.txt` | read the same document |
| Search, `GET /api/partner/search` | its index is built from the same document |
| « Public » view, `GET /llms.txt` and `GET /api/portal/apis/{name}/context.md`, signed out | written without it |
| Changes, calendar, guides, SDK, contract for a client, trial, MCP, internal Markdown and search | refused to a partner (403), masked or not |

## Search the partner portal

Context: Catalogue. Trigger: a person of a partner company types in the search of the « Portail partenaires »
(`GET /api/partner/search?q=`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `SearchPartnerCatalogue` | `Text: text` |
| Reads | Gateway | `IKeptPartnerCataloguesGateway.Read` | the view of the company of the caller |
| Domain | Value object | `CatalogueIndex` | the inverted index of the names of that view, built at each search ([Catalogue search](../catalogue-search/README.md)) |
| Outcome | Read Model | `PartnerSearchViewModel` | `Results` (the API, the operation and the field, the most 50), `Total` |

Rule: a term that names only what is masked, or what is not open, finds nothing, with the same answer as a term that names
nothing: « Aucun résultat pour « methods.delete » ».

Observed: in the « Partenaires » tab, « Masqué aux partenaires » lists each mask, « internalRiskScore de payments.get
(réponse 200) », with « Lever le masque de … »; « Opération » and « Élément à masquer » choose the next one, a field a
request requires being named and not offered. The « Journal des décisions » holds « Inès · masque methods.delete ·
2026-12-14 10:05 » among the openings, the Overview « **Inès** a masqué methods.delete aux partenaires (acme-payments) ·
2026-12-14 ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Mask a part of an API, or lift the mask | #595 AC-01; Q1, Q2, Q3, Q4 |
| Write the views without what is masked | #595 AC-02, AC-04, AC-05; Q4, Q5 |
| Search the partner portal | #595 AC-03, AC-05; Q5 |

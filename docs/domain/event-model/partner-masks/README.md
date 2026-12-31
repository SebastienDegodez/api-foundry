# Masks on an API for its partners

An administrator of the space of the team that owns an API masks an operation of it, one of its fields or one of its examples from every partner company, or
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
    DecidePartnerMask : who manages the partners of the owner team masks a part of the API from the partners, or lifts the mask
    ProjectPartnerCatalogues : the view of each company, written without what is masked
    ProjectPublicCatalogue : the « public » view, written without what is masked
  section Query
    ReadPartnerOpenings : what is masked, the operations that may still be, and the journal, in the « Partenaires » tab
    ReadMaskableParts : the fields and the examples of one operation that may still be masked
    ListTeamPartnerDecisions : the masks in the decision journal of the team
    SearchPartnerCatalogue : the names a partner may find
  section Read Model
    PartnerMaskDecisions : the journal of the masks, the last decision about a part of an API decides
```

## Mask a part of an API, or lift the mask

Context: Catalogue. Trigger: an administrator of the space of the owner team chooses an operation, then the whole of it, one of its fields or
one of its examples, and « Masquer aux partenaires », or « Lever le masque de … », in the « Partenaires » tab of the page
of an API (`PUT /api/portal/apis/{name}/partner-masks`, `{ operation, field: { place, status, path } | example, masked }`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DecidePartnerMask` | `Id: PartnerDecisionId`, `Api: ApiName`, `Part: MaskedPart` (`MaskedOperation`, `MaskedField` (`Field: FieldSpot`) or `MaskedExample`, each with its `Operation: OperationKey`), `Kind: PartnerMaskKind` (masking or lifting), `By: PartnerDecider` |
| Reads | Port | `IUserAuthorization.AdministeredTeamSpaces`, `TeamSpaces` | the team spaces the caller administers, the right « Partners: Manage »; the others they belong to |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IKeptApiOperationsGateway.Read` and `AnswersOf` | the owner of the API, its examples, its operations and the fields of their responses: `MaskableContract` |
| Reads | Gateway | `IPartnerDecisionJournalGateway.ReadMasks` | `PartnerMaskDecisions` |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `IPartnerDecisionJournalGateway.Record` | `PartnerMaskDecision`: the move, the mask (`PartnerMask`: the part and the `operationId` of its operation) and its `PartnerDecisionTrace`; one line `masking` or `lifting` beside the lines `opening` and `closing`, in the same file or the same table |
| Refusal | Exception | `PartnerOpeningReservedToOwnerTeam` (403) | `[api]`, as for an opening |
| Refusal | Exception | `ApiNotInCatalogue` (404) | `[api]`, as for an opening |
| Refusal | Exception | `PartnersManagementMissing` (403, new) | `[team]`: a member of the owner team without the right « Partners: Manage », as for an opening |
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
- **It follows its field.** A masked field no longer in its place is masked where the same operation now holds it, in the
  request or in the responses as before: by the same path (`note` of the body, then of the query), or by one that ends
  with it (`note`, then `details.note`). A field renamed is not followed: its mask is `absent`, and the tab asks for the
  new name.
- **At once (Q4).** The entry point writes the views again before it answers, by the pass the host also runs.
- **The owner team is told what it costs.** The tab counts the texts withheld because they name what is masked: a name
  that is a common word (`reason`, `refund`) withholds many. The same count holds, each once, those of the open part that at
  least one company does not read because they name what it may not
  ([Open part of an API](../partner-content/README.md)), never which company. It also counts the breaking changes with a published guide that
  a company does not read whole ([Change notices of the partner portal](../partner-changes/README.md)).

## Read what may be masked in an operation

Context: Catalogue. Trigger: a person of the owner team chooses an operation in the « Partenaires » tab
(`GET /api/portal/apis/{name}/partner-masks?operation=`). One operation at a time: a large contract has thousands of
fields, and the tab, given again at each mask, holds the names of its operations alone.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadMaskableParts` | `Api: ApiName`, `Operation: OperationKey` |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IKeptApiOperationsGateway.Read` and `AnswersOf`, `IKeptPartnerDecisionsGateway.ReadMasks` | the contract in force and its masks |
| Outcome | Read Model | `MaskablePartsViewModel` | `Operation`, `Fields` (each with whether a request requires it), `Examples`: those no mask hides yet |
| Refusal | Exception | `PartnerOpeningReservedToOwnerTeam` (403) | `[api]` |
| Refusal | Exception | `ApiNotInCatalogue` (404) | `[api]`, as for an opening |
| Refusal | Exception | `PartnerMaskTargetUnknown` (404) | `[operation]`: the contract holds no such operation, or it is masked whole |

## Write the views without what is masked

Context: Catalogue. Trigger: each pass of `ProjectPartnerCatalogues`, followed by
`ProjectPublicCatalogue`, and each decision.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Gateway | `IKeptPartnerDecisionsGateway.ReadMasks` | `PartnerMasks`: those of the API in force |
| Domain | Value object | `MaskedNames` | the names of the operations, of the fields and of the examples hidden, but those a partner still reads |
| State change | Read Model | `PartnerView`, `PublicCatalogueView` | the operations, the fields and the examples left, and the texts that tell nothing hidden |

Rules:

- **Written without, never filtered at the reading.** The document of a company holds nothing of what is masked; the page,
  the Markdown, the index and the search read nothing else.
- **One writing for both views, one at a time.** The same pass writes the views of the companies, then the « public » one,
  each whatever became of the other: at its interval (a minute by default, five at most) and after each decision. In a
  process, a pass waits for the one before it, from what it reads to what it writes: a pass that read before a mask never
  writes after the one that read it. Between replicas nothing waits: a pass already running on another one when a mask is
  put may write the former view after it, until the next pass of any replica. A masked part is therefore read by no
  partner after the interval and the duration of a pass, unless every writing fails, or the interval is zero.
- **A text that names it is left out whole.** The description of the API or of an operation, a group, or an example whose
  name writes the name of a masked operation (its `operationId`, its path, its channel), of a masked field, of a field only
  a masked operation holds, or of a masked example, is not shown, nor are the accesses of an operation once one names it: cutting a part of it would tell that something was. A name
  still visible to the partner in that place tells nothing.
- **In any usual form; when in doubt, left out.** A name is read by its letters and its digits alone, whatever their case,
  what separates its words, and what escapes them in an address, in HTML or in Markdown: `internalNote`, `internal_note`,
  `Internal notes`. A path is read by its segments, after any prefix, whatever stands for its parameters:
  `https://api.acme.example/v1/methods/42`. A path a visible operation has too tells the masked one only beside its verb. A
  longer visible name or path that holds a masked one tells nothing: `refunds` in `refunds.create`.
- **What it does not read.** The meaning of a prose that names nothing, a name with an HTML tag inside it, a path followed
  by an extension (`/refunds.json`).
- **The responses without what is masked.** The view of a company holds the responses of each operation but their masked
  fields, and but a description that would name one. The « public » view holds none of them.
- **The rules of a field.** The values, the pattern, the format or the unit of a field a partner reads, of the request or of a
  response, are left out whole when one of them names what is masked, as they are from the mock.
- **What the contract says of a field.** Its description, its default value and its example are each left out when they name what
  is masked. A field that holds a masked one shows neither its default value nor its example: they may give the value of the masked field.
- **Nothing of a payload.** No payload of an example is written in a view for the partners. A story that shows one to a partner removes
  each masked member from it, and does not show an example it cannot read.
- **The « public » view too (A5.2).** A person of a partner company who is not signed in reads it as anyone does.

What a partner reaches, and where each stands:

| Surface | What becomes of a mask |
| --- | --- |
| Page of an API and of an operation, `GET /api/partner/apis/…` | written without it; a masked operation is `PageNotFound`, as one that exists nowhere |
| Markdown and index, `…/operations/{operation}.md`, `GET /api/partner/llms.txt` | read the same document |
| Search, `GET /api/partner/search` | its index is built from the same document |
| « Public » view, `GET /llms.txt` and `GET /api/portal/apis/{name}/context.md`, signed out | written without it |
| Notices and « Changements », `GET /api/partner/catalogue` and `…/apis/{name}/changes` | written without a change of it, nor a guide that names it ([Change notices of the partner portal](../partner-changes/README.md)) |
| The internal pages of the changes, calendar, guides, SDK, contract for a client, trial, MCP, internal Markdown and search | refused to a partner (403), masked or not |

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
nothing: « Aucun résultat pour « methods.delete » ». The page asks once the person stops typing.

Observed: in the « Partenaires » tab, « Masqué aux partenaires » lists each mask, « internalRiskScore de payments.get
(réponse 200) », with « Lever le masque de … »; « Opération » and « Élément à masquer » choose the next one, a field a
request requires being named and not offered; what was masked or lifted is announced, and the focus stays in the section.
Once texts are withheld, it says how many. The « Journal des décisions » holds « Inès · masque methods.delete ·
2026-12-14 10:05 » among the openings, the Overview « **Inès** a masqué methods.delete aux partenaires (acme-payments) ·
2026-12-14 ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Mask a part of an API, or lift the mask | #595 AC-01; Q1, Q2, Q3, Q4 |
| Read what may be masked in an operation | #595 AC-01; Q2 |
| Write the views without what is masked | #595 AC-02, AC-04, AC-05; Q4, Q5; #1030 AC-05; #1023 AC-05 |
| Search the partner portal | #595 AC-03, AC-05; Q5 |

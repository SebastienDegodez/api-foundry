# Change notices of the partner portal

When the owner team of an API publishes the reviewed migration guide of a breaking change, each partner company the API is
open to reads it in its portal: a notice dated the day of the publication, which leads to the « Changements » page of the
API, the change and its guide. A partner reads the open part alone: a change of what is masked does not exist for them, and
nothing names a team, a consumer, a repository nor the traffic (FR-609, FR-602, FR-607, NFR-07, principle 7).

Contexts: [Catalogue](../catalogue.md), which writes the changes into the view of each partner company in the pass that
writes its [open part](../partner-content/README.md), from the comparisons of the versions
([API catalogue](../api-catalogue/README.md)), the guides the owner team published
([Migration guides](../migration-guides/README.md)), the end announced for the version in force
([Release calendar](../release-calendar/README.md)) and the masks ([Masks on an API for its partners](../partner-masks/README.md)).

```mermaid
timeline
  title Change notices of the partner portal
  section Command
    ProjectPartnerCatalogues : the pass writes, for each API open to a company, its published breaking changes
  section Query
    ReadPartnerCatalogue : the notices, on the portal of the company
    ReadPartnerChanges : the changes of one API and their guides
  section Read Model
    PartnerView : the view of one company, with the changes of each API in it
```

## Write the published changes into the view of each company

Context: Catalogue. Trigger: the pass that writes the view of each partner company (`ProjectPartnerCatalogues`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectPartnerCatalogues` | `Pass: PassId` |
| Reads | Port | `IPartnerContentSources` (new) | the operations of each API, the guides published, the ends announced, and the internal names Foundry knows |
| Domain | Value object | `OpenPart` (new) | the changes a partner may read, and the text of their guides: `PublishedChange` in, `PartnerVersionChanges` out |
| Domain | Value object | `InternalNames` (new) | the owner teams, the teams and the services declared, the teams subscribed, the services seen calling, the repositories |
| State change | Read Model | `PartnerView` | `PartnerApiContent.Changes`: list of `PartnerVersionChanges` (`Release`: the versions compared and the date the version in force is served until; `Changes`: the operation, the change and its `PartnerGuide`) |

Rules:

- **At the publication of the guide.** A breaking change whose guide is in review, rejected or absent gives no notice. The
  notice is dated by the day (UTC) of the review that published the guide.
- **Derived, never sent.** The pass writes the notices again from the guides published: one vanishes when its pull request
  closes, when its comparison is replaced, or when the API is closed to the company, awaits the answer of its owner team or
  becomes private. A company the API is opened to later reads the notice at the date of the guide.
- **A change of what is masked does not exist.** It is left out when its operation is masked, when a mask covers its field
  or may have followed it into the new version, or when its words name something masked. A mask put after the publication
  takes the notice away, and lifting it gives it back at its date.
- **A guide that names what it should not is withheld, the change stays.** An explanation that names something masked or
  an internal name is left out whole. So are the calls, which are also left out when they write a field masked in the
  request, whatever else bears that name, or come from an example that is masked or taken from the traffic. The page does
  not say that a text is missing.
- **Where the example of a guide comes from.** It is kept with the guide when the team accepts it. For a guide accepted
  before, the delivered example tells; when none does, the calls are left out.
- **What it does not read.** An internal name Foundry does not know, or a figure of the traffic typed in an explanation:
  the owner team reviews the guide before it publishes it.

## Read the notices and the changes of an API

Context: Catalogue. Trigger: `GET /api/partner/catalogue` and `GET /api/partner/apis/{name}/changes`, a person of a partner
company alone (`NotAPartner`, 403, for anyone else).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPartnerCatalogue`, `ReadPartnerChanges` (new) | none; `Api: text` |
| Reads | Port | `IUserAuthorization.PartnerCompany` | the company of the caller |
| Reads | Gateway | `IKeptPartnerCataloguesGateway.Read` | `PartnerView` of that company |
| Outcome | Read Model | `PartnerNoticeViewModel` (new) | `Api`, `Operation`, `PublishedOn`; one for an API, an operation and a day, the most recent first |
| Outcome | Read Model | `PartnerChangesViewModel` (new) | `Api`, `Versions` (`CurrentVersion`, `ProposedVersion`, `ServedUntil`, `Changes` (`Operation`, `Change`, `Guide` (`ReviewedOn`, `Explanation`, `Before`, `After`))) |
| Refusal | Exception | `PageNotFound` (404) | no parameter: an API not open, exactly as one that exists nowhere |

Rule: the end of the version in force is shown once announced, and nothing about it before; which teams migrated is never
written.

Observed: the portal lists « Avis de changement », « Changement cassant sur acme-payments · refunds.create · 2026-12-15 »,
a link to the changes of the API (`#partner-changes/<name>`), which its page also gives (« Changements »). There, under
« v2.3.0 → v3.0.0 » and « v2.3.0 servie jusqu'au 2027-03-31 », each change (« reason devient obligatoire dans
refunds.create ») with its explanation, « Avant » and « Après », and « relu par l'équipe propriétaire le 2026-12-15 »;
« Aucun changement cassant publié pour … » without any.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Write the published changes into the view of each company | #607 AC-01, AC-02, AC-03, AC-04 |
| Read the notices and the changes of an API | #607 AC-01, AC-02, AC-04 |

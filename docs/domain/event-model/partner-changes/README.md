# Change notices of the partner portal

When the owner team of an API publishes the reviewed migration guide of a breaking change, each partner company the API is
open to reads it in its portal: a notice dated the day of the publication, which leads to the « Changements » page of the
API, the change and its guide. A partner reads the open part alone: a change of what is masked does not exist for them, and
nothing names a team, a consumer, a repository, another partner company, an API not open to theirs, nor the traffic (FR-609,
FR-602, FR-607, NFR-07, principle 7).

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
| Reads | Port | `IPartnerContentSources` (new) | the operations of each API, the guides published, the ends announced, the services seen calling the APIs of the catalogue, the names Team context knows (`ITeamSpaceNames`) and those the administrators of the instance gave to the team spaces (`IGivenSpaceNames`); none when a source of names cannot be read |
| Reads | Gateway | `IKeptCatalogueGateway`, `IPartnerCompaniesGateway` | the whole internal view, private APIs included, for the names it holds; the partner companies |
| Domain | Value object | `OpenPart` (new) | the changes a partner may read, and the text of their guides: `PublishedVersion` in, `PartnerChange` out |
| Domain | Value object | `KnownNames` (new) | the names of the whole catalogue (APIs, owner teams, repositories, services calling a version), those of Team context (team spaces, services declared, repositories bound or named in the settings of a team), the identifier of each team space created or renamed in Foundry with every name it has or had, the services seen calling, and the partner companies, those withdrawn included, by each name and each address they have or had |
| Domain | Value object | `InternalNames` (new) | of these names, those one company may not read: all but its own, the APIs open to it and what it reads of the API; or none can be told (`Unreadable`), and every text is withheld |
| Domain | Value object | `VersionComparisons` | `Replaced` (new): the merged comparisons a more recent one replaced, for an API ten at most with a breaking change and ten without; `ToldOf`: those the partners read of, never a replaced one without a breaking change |
| State change | Read Model | `PartnerView` | `PartnerApiContent.Changes`: list of `PartnerVersionChanges` (`Release`: the versions compared, the date the version in force is served until and whether the other one is only proposed; `Changes`: the operation, the change and its `PartnerGuide`) |

Rules:

- **At the publication of the guide.** A breaking change whose guide is in review, rejected or absent gives no notice. The
  notice is dated by the day (UTC) of the review that published the guide.
- **Derived, never sent.** The pass writes the notices again from the guides published: one vanishes when its pull request
  closes without a merge, when the shape it proposes changes until its new guide is reviewed, or when the API is closed to
  the company, awaits the answer of its owner team or becomes private. A company the API is opened to later reads the
  notice at the date of the guide.
- **As long as the version it breaks is served.** Once merged, a version stays told until the end announced for the version
  it breaks, that day (UTC) included. While no end is announced, nothing tells Foundry that this version is no longer served:
  the change stays told, whatever version came into force since. A more recent comparison of the API, which replaces it on the
  internal pages, takes nothing away here; but an end can no longer be announced once it did.
- **Proposed until merged.** The page marks « proposée » a version whose pull request is not merged: it may change, or never
  be. The notice names no version, and bears no mark.
- **A change of what is masked does not exist.** It is left out when its operation is masked, when a mask of that operation
  covers its field, or when a masked field leaves its place, or is no longer in the contract in force, and the new version
  brings one of the same name elsewhere: it may be that one. The same name masked in another operation, or that stays in
  its place, takes no change away. It is also left out when its value or an alternative on its way names something masked.
  A mask put after the publication takes the notice away, and lifting it gives it back at its date.
- **A change that names the inside is told without that name.** A partner is told of every breaking change of what it reads (P6.9).
  When the value of the change, or an alternative on its way, holds a name the company may not read (a team, a service, a repository,
  another company or an API not open to it), only that value or that alternative is left out, for that company: the page says « une valeur
  retirée de l'énumération reason de la requête », and the notice, which bears no value, is the same.
- **A guide that names what it should not is withheld, the change stays.** Each text is judged for each company: the
  explanation that names another company or an API not open to one of them is left out for it, and read by the others it
  tells nothing. It is left out whole. So are the calls, which are also left out when they write a field masked in the
  request, whatever else bears that name, or come from an example that is masked or taken from the traffic.
- **In the usual forms of a name.** Case, accents, hyphens, camel case, a plural, the `I` of a C# interface, a number that
  follows, and the escapes of an address or of HTML.
- **A common word given as a name withholds much.** The name of a [team space](../space-creation/README.md) is looked for as
  any other: a space shown as « Paiements » withholds, from every partner, each text of a guide that writes « paiements »,
  and still does once the space has another name, since its journal is never rewritten. A name the partner reads anyway, its
  own or that of an API open to it, withholds nothing. The form where the name is typed says so.
- **When in doubt, withheld.** When the team folders, the journal of the team spaces, the `services.yaml` or the `config.yaml` of a team, or the operations
  kept of an API of the catalogue cannot be read, or a line of that journal is one this version does not apply, every text is withheld from every company, and every change told without its value and its alternatives, until they can: the name missed
  could be in any of them. Foundry writes to its log which file, which journal or the operations of which API, and why, once for each state.
  An absent file, an empty one or one that holds comments alone declares no name and withholds nothing; neither does what is
  kept of an API gone from the catalogue.
- **The partner is told nothing, the owner team how many.** A guide that shows no call says « Aucun exemple d'appel n'est
  publié pour ce changement », whether it has none or has one that is withheld. The « Partenaires » tab of the API tells
  its owner team how many published changes at least one company does not read, or not whole, a value left out included, never which company nor why:
  a team may not know who the partners of another are. The count is for information: the review of a guide is final
  ([Migration guides](../migration-guides/README.md)), so the page where the team reviews it says, before it accepts, that
  the partners read it and which names withhold a text from them.
- **Where the example of a guide comes from.** It is kept with the guide when the team accepts it. For a guide accepted
  before, nothing tells: the calls are left out for good, as this guide cannot be reviewed again while the shape proposed
  stays the same. A new shape brings a new guide, whose example is kept.
- **What it does not read.** An internal name Foundry does not know (a team space known by a role or by the work kept under it alone,
  an entry of `services.yaml` without a name, the API of a
  contract still in design), the short name of a company (« Norda » for « Norda Bank »), a repository covered only by a binding
  to a whole owner, a name escaped twice, or a figure of the traffic typed in an explanation: the owner team reviews the guide before it publishes it. The
  texts of the contract itself are judged by the same names ([Open part of an API](../partner-content/README.md)).

## Read the notices and the changes of an API

Context: Catalogue. Trigger: `GET /api/partner/catalogue` and `GET /api/partner/apis/{name}/changes`, a person of a partner
company alone (`NotAPartner`, 403, for anyone else).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPartnerCatalogue`, `ReadPartnerChanges` (new) | none; `Api: text` |
| Reads | Port | `IUserAuthorization.PartnerCompany` | the company of the caller |
| Reads | Gateway | `IKeptPartnerCataloguesGateway.Read` | `PartnerView` of that company |
| Outcome | Read Model | `PartnerNoticeViewModel` (new) | `Api`, `Operation`, `PublishedOn`; one for an API, an operation and a day, the most recent first |
| Outcome | Read Model | `PartnerChangesViewModel` (new) | `Api`, `Versions` (`CurrentVersion`, `ProposedVersion`, `Proposed`, `ServedUntil`, `Changes` (`Operation`, `Change`, `Guide` (`ReviewedOn`, `Explanation`, `Before`, `After`))) |
| Refusal | Exception | `PageNotFound` (404) | no parameter: an API not open, exactly as one that exists nowhere |

Rule: the end of the version in force is shown once announced, and nothing about it before; which teams migrated is never
written.

Observed: the portal lists « Avis de changement », « Changement cassant sur acme-payments · refunds.create · 2026-12-15 »,
a link to the changes of the API (`#partner-changes/<name>`), which its page also gives (« Changements »). There, under
« v2.3.0 → v3.0.0 (proposée) » and « v2.3.0 servie jusqu'au 2027-03-31 », each change (« reason devient obligatoire dans
refunds.create ») with its explanation, « Avant » and « Après », and « relu par l'équipe propriétaire le 2026-12-15 »;
« Aucun changement cassant publié pour … » without any.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Write the published changes into the view of each company | #607 AC-01, AC-02, AC-03, AC-04 |
| Read the notices and the changes of an API | #607 AC-01, AC-02, AC-04 |

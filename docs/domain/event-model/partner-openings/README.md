# Openings of an API to partner companies

An API is internal by default (principle 7). An administrator of the space of the team that owns it opens it to a named partner company, or
closes it again, by a decision traced with who made it, when and for which company; within five minutes, a person of that
company sees it in the « Portail partenaires » of their company, with its name, its version and the date it was verified,
and nothing else. An API not open to the company answers exactly as one that exists nowhere (FR-601, P6.1, NFR-07).

Contexts: [Catalogue](../catalogue.md), which keeps the journal of the openings through its port
`IPartnerDecisionJournalGateway` (new) and writes one view per partner company through `IPartnerCatalogueStoreGateway`
(new), from what the last pass of the catalogue kept ([API catalogue](../api-catalogue/README.md)); the owner team is the
one the catalogue entry keeps ([API ownership](../api-ownership/README.md)); the identity of a person of a partner company
is read by the security adapter behind `IUserAuthorization` (Shared). PRD: FR-601, FR-603, NFR-07, P6.1.

```mermaid
timeline
  title Openings of an API to partner companies
  section Command
    DecidePartnerOpening : who manages the partners of the owner team opens or closes the API to a declared partner company
    AnswerPartnerProposal : who manages the partners of the owner team confirms or dismisses an opening an import proposed
    ProjectPartnerCatalogues : a pass writes the view of each partner company from the last catalogue and the journal
  section Query
    ReadPartnerOpenings : the « Partenaires » tab of the page of an API and the journal of its decisions
    ListTeamPartnerDecisions : the openings and closings of the APIs of a team space, in its decision journal
    ReadPartnerCatalogue : the « Portail partenaires » of the caller's company
    ReadPartnerApi : one API open to that company, PageNotFound otherwise
    SearchPartnerCatalogue : the APIs, operations and fields of that view a term names
  section Read Model
    PartnerDecisions : the journal of the openings, the last decision about an API and a company decides
    PartnerCatalogue : the view of one company, its APIs open by name with their version and the date of the pass
```

## Who is a partner

Context: Shared (security), read by every use case below.

- **The issuer decides.** An administrator of the instance declares the partner companies
  ([Partner companies](../partner-companies/README.md)), and the platform may seed some by settings (`foundry.partners`, a
  list of slugs, and for each `foundry.partner.<slug>.name` and `foundry.partner.<slug>.issuer`); each company has its own
  OIDC issuer, distinct from the internal one (`FOUNDRY_OIDC_AUTH_SERVER_URL`), and the same issuer seeded twice stops the
  start. A company withdrawn, then declared again, has none of the openings it had.
- **Then the group.** A token of that issuer is a person of the company only when its groups name `partner:<slug>`, or when
  it is the administrator declared for the company; any other token of that issuer is nobody's: no team, no company.
- **Never an internal team (AC-04).** Every other group of a partner identity (`payments-team`, the administrators'
  group) is never read as a team: `TeamSpaces()` is empty, no consented team space, never an administrator.
- **Refused inside (NFR-07).** Every internal route refuses a partner (`NotAnInternalUser`, 403): the default and the
  fallback authorization policies ask `IUserAuthorization.RequireInternalUser`, and the use cases of the catalogue and
  its search ask it too. A partner reads only `/api/partner`.

## Open or close an API to a partner company

Context: Catalogue. Trigger: an administrator of the space of the owner team chooses « Ouvrir à Lumen Bank » or « Refermer à Lumen Bank » in
the « Partenaires » tab of the page of an API (`PUT` or `DELETE /api/portal/apis/{name}/partners/{company}`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DecidePartnerOpening` (new) | `Id: PartnerDecisionId` (new, given by the entry point), `Move: PartnerMove` (new: `Opening: PartnerOpening` (`Api: ApiName`, `Company: PartnerCompanyId`), `Kind: PartnerDecisionKind`, opening or closing), `By: PartnerDecider` (new, the name of the caller, `preferred_username`) |
| Reads | Port | `IUserAuthorization.AdministeredTeamSpaces`, `TeamSpaces` | the team spaces the caller administers, the right « Partners: Manage » ([roles](../space-roles/README.md)); the others they belong to |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the owner of the API |
| Reads | Gateway | `IPartnerCompaniesGateway.Read` | the partner companies of the platform, seeded or declared |
| Reads | Gateway | `IPartnerDecisionJournalGateway.Read` (new) | `PartnerDecisions` (new): the journal of the openings |
| Reads | Clock | `TimeProvider` | the instant of the decision |
| State change | Journal | `IPartnerDecisionJournalGateway.Record` (new) | `PartnerDecision` (new): the move and its `PartnerDecisionTrace` (who, when). `<foundry.decisions.directory>/.catalogue/partner-decisions.jsonl`, one line per decision, appended; or one row of `partner_decisions` in the database of the state (SQLite or PostgreSQL); never rewritten |
| Refusal | Exception | `PartnerOpeningReservedToOwnerTeam` (403) | `[api]`: « réservé à l'équipe propriétaire »; the caller belongs to no team that owns the API, or the API has none |
| Refusal | Exception | `ApiNotInCatalogue` (404) | `[api]`: the catalogue does not hold the API, or it is private to a team the caller does not belong to: `CheckApiSeen` answers before the rest, the same for both |
| Refusal | Exception | `PartnersManagementMissing` (403, new) | `[team]`: a member of the owner team without the right « Partners: Manage » |
| Refusal | Exception | `PartnerCompanyUnknown` (404) | `[company]`: the platform knows no such company |
| Refusal | Exception | `NotAnInternalUser` (403) | a person of a partner company, at the route; the use case refuses them anyway, a partner having no team |

Rules:

- **Who administers the space of the owner team (A2.2, instead of any member, Q1).** What leaves the company asks the right
  « Partners: Manage », which comes from that role alone, never from a right on a single API; the decision is traced with their name.
- **The last decision decides.** An API is open to a company while the last decision about them opened it; before the
  first one, it is internal.
- **Nothing that changes nothing.** Opening an API already open, or closing one that is not, records nothing.
- **Recorded once.** An entry already recorded under its identifier is not recorded twice.
- The answer is the tab as it now is (`ReadPartnerOpenings`).
- **In the journal of the owner team.** The decision shows in the decision journal of each team that owns the API (the
  Overview), besides the « Partenaires » tab of the API ([Read the openings in the journal of the team](#read-the-openings-in-the-journal-of-the-team)).

## Answer an opening an import proposed

Context: Catalogue. Trigger: an administrator of the space of the owner team chooses « Confirmer » or « Écarter » on the line
« Lumen Bank · à confirmer » of the « Partenaires » tab (`PUT` or `DELETE /api/portal/apis/{name}/partners/{company}/proposal`),
after the [import of the company](../partner-companies/README.md#import-a-partner-company).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AnswerPartnerProposal` (new) | `Id: PartnerDecisionId`, `Opening: PartnerOpening`, `Confirmed: bool`, `By: PartnerDecider` |
| Reads | Port, gateway, clock | those of an opening | |
| State change | Journal | `IPartnerDecisionJournalGateway.Record` | `PartnerDecision`: confirmed, the usual opening; dismissed, the kind `dismissal` (new) |
| Refusal | Exception | `PartnerOpeningReservedToOwnerTeam`, `PartnersManagementMissing` (403), `ApiNotInCatalogue`, `PartnerCompanyUnknown` (404) | as for an opening |
| Refusal | Exception | `PartnerOpeningNotAwaited` (409, new) | `[api, company]`: nothing awaits an answer, or another one was given, were it at the same instant |

Rules:

- **Deduced, never kept.** An opening awaits an answer while the company is the one the import declared, the API is still owned by a
  team it was proposed to, and no opening, closing or dismissal of it was decided since. A withdrawal, a direct opening, another
  owner or an API gone from the catalogue ends it without a decision; back in the catalogue, still owned by that team, the API
  awaits its answer again.
- **It opens nothing and tells the partner nothing (NFR-07).** The view of the company is written from the openings alone.
- **The same answer again traces nothing**; a different one is refused, of two made at once too: the journal admits an
  answer on what it holds as it records it, one decision at a time for an API.

## Write the view of each partner company

Context: Catalogue. Trigger: a hosted worker, every minute by default (`foundry.catalogue.partner-projection-interval`,
env `FOUNDRY_CATALOGUE_PARTNER_PROJECTION_INTERVAL`, five minutes at most, zero switches it off), on each replica.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectPartnerCatalogues` (new) | `Pass: PassId` |
| Reads | Gateway | `IPartnerCompaniesGateway.Read` | the partner companies of the platform; none, the pass writes nothing |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | what the last pass of the catalogue kept, never Microcks |
| Reads | Gateway | `IPartnerDecisionJournalGateway.Read` | the journal of the openings |
| State change | Read Model | `PartnerCatalogue` (new) | `Company: PartnerCompanyId`, `Apis: list of PartnerApi` (new: `Api: ApiIdentity`, `VerifiedAt: date`), by name |
| Writes | Gateway | `IPartnerCatalogueStoreGateway.Write` (new) | `.catalogue/partners/<slug>.json` whole, or the row of the company in `partner_catalogues` |

Rules:

- **One document per audience.** The view of a company is written for it alone, never an internal document filtered at
  the reading.
- **Only what is open, with a contract.** An API is in the view of a company while it is open to it and the catalogue
  holds its contract; an API without contract never is, nor an API private to its owner team (A5.2), opened or not.
- **Only what a team owns, at the next request.** An API without owner stays in the view and is left out each time it is read
  ([API ownership](../api-ownership/README.md#an-api-without-owner)): its opening is kept, and counts again once a team owns it.
- **Name, version, date.** The view keeps the name and the version in force of each API and the date of the pass of the
  catalogue that verified it, then its open part ([Open part of an API at the partner portal](../partner-content/README.md));
  no owner team, no traffic, no internal name.
- **Within five minutes (Q4).** The pass runs at least every five minutes; a longer interval stops the start. It takes
  no lock: two replicas write the same views from the same documents.

## Read the « Partenaires » tab

Context: Catalogue. Trigger: `GET /api/portal/apis/{name}/partners`, a person of the company.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPartnerOpenings` (new) | `Api: ApiName` |
| Reads | Port | `IUserAuthorization.RequireInternalUser`, `TeamSpaces` | refused to a partner; the teams of the caller |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IPartnerDecisionJournalGateway.Read`, `IPartnerCompaniesGateway.Read` | the owner, the journal, the companies |
| Outcome | Read Model | `PartnerOpeningsViewModel` (new) | `Api`, `Changeable: bool` (the caller manages the partners for the owner team), `MissingRightIn` (the owner team they belong to without that right), `Companies` (`Company`, `Name`, `Open`, `Awaiting`, an opening an import proposed that awaits its answer), `Decisions` (`By`, `At`, `Company`, `CompanyName`, `Kind`), the most recent first |

An API the caller does not see in the catalogue, private to another team (A5.2) or absent from it, is refused with
`ApiNotInCatalogue` (404), the same for both. The tab also shows what is masked from the partners
([Masks on an API for its partners](../partner-masks/README.md)), whose decisions its journal holds among the openings.

## Read the openings in the journal of the team

Context: Catalogue. Trigger: a member of a team space opens the Overview, whose decision log reads
`GET /api/partner-decisions` beside `GET /api/decisions` ([Decision journal](../decision-journal/README.md)), the team
space being the one of the request (`Foundry-Team-Space`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTeamPartnerDecisions` (new) | `TeamSpaceId: TeamSpaceId` |
| Reads | Port | `IUserAuthorization.RequireInternalUser`, `RequireTeamMember` | a partner refused first (`NotAnInternalUser`, 403), then anyone outside the team space (`NotATeamSpaceMember`, 403) |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | `CatalogueEntries.OwnedBy` (new): the APIs the team owns, alone or with others, private ones included; none before the first pass |
| Reads | Gateway | `IKeptPartnerDecisionsGateway.Read`, `IPartnerCompaniesGateway.Read` | `PartnerDecisions.About` (a set of APIs, new): their decisions, the most recent first; the names of the companies |
| Reads | Gateway | `IKeptRecettesGateway.About` | the declarations and withdrawals of their [recette addresses](../recette-addresses/README.md), told without the address |
| Outcome | Read Model | `TeamPartnerDecisionsViewModel` (new) | `Decisions` (`Api`, `By`, `At`, `Company`, `CompanyName`, `Kind`), the most recent first |

Rules:

- **One journal, no copy.** The decision is kept once, in the journal of the openings; the journal of the team reads it
  there, so the tab of the API and the journal of the team never disagree. Nothing is written in the journal of the
  proposals' decisions, whose entries are about an item of a proposal.
- **The owner as the catalogue now keeps it.** The decisions shown are those about the APIs the team owns at the last
  pass: an API handed to another team takes its journal of openings with it. An API without owner, or one of an unknown owner,
  is in no team's journal (its decisions remain in its tab).
- **Isolation (§11).** A team reads only its own journal: the openings of an API of another team, private or not, never
  show in it.
- **Merged by time.** The Overview merges both journals, the most recent first; a decision on a proposal whose time is
  unknown keeps its place. The log keeps its four latest lines.

The masks of the APIs of the team ([Masks on an API for its partners](../partner-masks/README.md)) come with them.

Observed: in the « Journal des décisions » of the Overview, « **Inès** a ouvert acme-payments à Lumen Bank · 2026-12-10 »,
then « **Inès** a refermé acme-payments à Lumen Bank · 2026-12-12 », the day in the person's time zone.

## Read the « Portail partenaires »

Context: Catalogue. Trigger: `GET /api/partner/catalogue`, `GET /api/partner/apis/{name}`, `GET /api/partner/search?q=`,
a person of a partner company alone (`NotAPartner`, 403, for anyone else).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPartnerCatalogue`, `ReadPartnerApi`, `SearchPartnerCatalogue` (new) | none; `Api: text`; `Text: text` |
| Reads | Port | `IUserAuthorization.PartnerCompany` (new) | the company of the caller |
| Reads | Gateway | `IKeptPartnerCataloguesGateway.Read` (new) | the view of that company, none before the first pass |
| Outcome | Read Model | `PartnerCatalogueViewModel` (new), `PartnerApiViewModel` (new), `PartnerSearchViewModel` (new) | `Company`, `Name`, `Apis` (`Name`, `Version`, `VerifiedAt`); one API; `Results`, `Total` ([Search the partner portal](../partner-masks/README.md#search-the-partner-portal)) |
| Refusal | Exception | `PageNotFound` (404) | no parameter: an API not open to the company, exactly as one that exists nowhere (Q5) |

Rules:

- **No enumeration (AC-03, NFR-07).** An API not open and an API that exists nowhere answer the same 404, byte for byte,
  « Page introuvable »; the search finds an API not open no more than a word that names nothing.
- **Nothing else.** The portal shows the name, the version and « vérifiée le » of each API open to the company.

Observed: the « Partenaires » tab of the page of an API, after « Qualité »: each company, « ouverte » or « non ouverte »,
« Ouvrir à … » or « Refermer à … » for who manages the partners, disabled with the missing right for the other members of the owner team, with « Le portail du partenaire montre le changement dans les 5
minutes. », and « Journal des décisions », « Inès · 2026-12-10 · Lumen Bank · ouverture ». Standalone, the page first asks
`/api/partner/catalogue`: a person of a partner company sees the « Portail partenaires », « Partenaire · Lumen Bank » in
the top bar, the APIs open to it and, at `#partners/<name>`, the page of one of them or « Page introuvable »; whatever
address they open, never the workspace.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Who is a partner | #593 AC-04; Q2 (Lumen Bank and its issuer seeded as test data) |
| Open or close an API to a partner company | #593 AC-02, AC-05, Q3; #879 AC-04 (closing will revoke the keys, a rule for the later stories) |
| Answer an opening an import proposed | #884 AC-02, AC-03; Q1 |
| Write the view of each partner company | #593 AC-01, AC-02, AC-05; Q4 |
| Read the « Partenaires » tab | #593 AC-02, AC-05; #879 AC-04 |
| Read the openings in the journal of the team | #593 AC-02, AC-05 (« journal de décisions de son équipe ») |
| Read the « Portail partenaires » | #593 AC-01, AC-02, AC-03, AC-05; Q5 |

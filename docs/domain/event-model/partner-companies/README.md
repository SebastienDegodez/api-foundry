# Partner companies welcomed by their federated identity

An administrator of the instance declares a partner company, with the OIDC issuer that federates its people and the e-mail
address of its administrator, by a decision traced with who made it and when. From then on, without a restart, a person of
that company signs in at their own provider, « Se connecter avec Lumen Bank », and arrives on the portal of their company,
without an account or a password in Foundry. The address of the portal of another company answers exactly as the one of a
company that does not exist (NFR-07).

Contexts: [Catalogue](../catalogue.md), which keeps the declarations through its port `IPartnerCompanyJournalGateway` (new);
the identity of a person of a partner company is read by the security adapter behind `IUserAuthorization` (Shared); the
sign-in is the one of the browser session ([First launch](../first-launch/README.md)), at the provider of the company. What a
company then reads is opened API by API by the owner teams ([Openings of an API to partner companies](../partner-openings/README.md)).
PRD: FR-603, FR-601, NFR-06, NFR-07.

```mermaid
timeline
  title Partner companies welcomed by their federated identity
  section Command
    DeclarePartnerCompany : an administrator of the instance declares a company, its issuer and its administrator
  section Query
    ListPartnerCompanies : the « Entreprises partenaires » of the Administration
    ReadPartnerSignIn : the company whose portal is at an address, before anyone is signed in
    ReadPartnerPortal : the portal of the caller's company at its own address, PageNotFound at any other
  section Read Model
    PartnerCompanies : the companies the settings seed and those declared, one per slug and one per issuer
```

## Declare a partner company

Context: Catalogue. Trigger: an administrator of the instance fills « Entreprises partenaires » in the Administration
(`POST /api/admin/partner-companies`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DeclarePartnerCompany` (new) | `Id: PartnerDeclarationId` (new, given by the entry point), `Company: FederatedCompany` (new: `Company: PartnerCompany`, whose slug comes from its name, `Federation: PartnerFederation` (new: `Issuer: PartnerIssuer` (new), `Administrator: PartnerAdministrator` (new, an e-mail address))), `By: PartnerDecider` (the name of the caller) |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | the administrators of the instance alone |
| Reads | Setting | `IPartnerIssuerSettings.Rules` (new) | `PartnerIssuerRules` (new): the internal issuers, the one of the instance and the one of the caller, and whether `http` is allowed (a test instance) |
| Reads | Gateway | `IPartnerCompaniesGateway.Read` (new) | `PartnerCompanies` (new): the companies seeded and declared |
| Reads | Clock | `TimeProvider` | the instant of the declaration |
| State change | Journal | `IPartnerCompanyJournalGateway.Record` (new) | `PartnerDeclaration` (new): the company and its `PartnerDecisionTrace` (who, when). `<foundry.decisions.directory>/.catalogue/partner-companies.jsonl`, one line per declaration, appended; or one row of `partner_companies` in the database of the state (SQLite or PostgreSQL); never rewritten |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone but an administrator of the instance |
| Refusal | Exception | `PartnerIssuerReserved` (422, new) | « cet émetteur est réservé à l'interne »: the issuer is an internal one |
| Refusal | Exception | `PartnerIssuerTaken` (409, new) | `[company]`: the issuer already federates another company |
| Refusal | Exception | `PartnerCompanyAlreadyDeclared` (409, new) | `[company]`: a company of this slug is already seeded or declared |
| Refusal | Exception | `PartnerIssuerUnreadable`, `PartnerAdministratorUnreadable`, `PartnerCompanyNameUnreadable` (422, new) | the issuer is no `https` address without credentials, query nor fragment; the administrator is no e-mail address; the name holds no letter nor digit |

Rules:

- **The administrator of the instance alone (Q1).** No team declares a company; the declaration is traced with the name of
  the administrator.
- **Never an internal issuer (AC-04, Q2, principle 7).** Otherwise the people of the instance would be taken for a partner's.
  Nothing is kept on a refusal, and the company is not listed.
- **One issuer, one company.** An issuer is compared as an address, whole, never by its start: the case of the host, the
  default port, a final slash do not make another issuer; another path does.
- **Seeded and declared together (Q4).** The companies the settings seed stay, are listed with the declared ones, and can not
  be declared again.
- **Decided on what is kept.** The store checks the company and its issuer again when it records, so that two administrators
  never both declare one company or one issuer.
- **It opens nothing.** A company sees no API until an owner team opens one to it.

## List the partner companies

Context: Catalogue. Trigger: the « Entreprises partenaires » panel of the Administration
(`GET /api/admin/partner-companies`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListPartnerCompanies` (new) | none |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | the administrators of the instance alone |
| Reads | Gateway | `IPartnerCompaniesGateway.Read` | the companies seeded and declared |
| Outcome | Read Model | `PartnerCompaniesViewModel` (new) | `Companies` (`Company`, `Name`, `Issuer`, `Administrator`, `DeclaredBy`, `DeclaredAt`), by name; no administrator, nobody and no date for a seeded one |

Observed: « Lumen Bank », `https://login.lumenbank.example`, marc.roy@lumenbank.example, « déclarée par Nadia le 2027-01-06 »;
« amorcée par les réglages de la plateforme » for a seeded one.

## Sign in at the provider of the company

Context: Shared (security), entry point. Trigger: a person opens the address of the portal of their company
(`#portal/lumen-bank`), signed out (`GET /api/partner/portals/{company}`), then chooses « Se connecter avec Lumen Bank »
(`GET /bff/partners/{company}/login`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPartnerSignIn` (new) | `Company: text`, as the address names it |
| Reads | Gateway | `IRecentPartnerCompaniesGateway.ReadRecent` (new) | the companies, read a second ago at most |
| Outcome | Read Model | `PartnerPortalViewModel` (new) | `Company`, `Name`; the entry point adds the address of the sign-in |
| Refusal | Exception | `PageNotFound` (404) | no parameter: no company has its portal at this address, or no sign-in is held by the server |
| Refusal | Entry point | `TooManyRequests` (429, new) | no parameter: the same client asked these addresses too often, `Retry-After` says when to ask again |
| Refusal | Exception | `PartnerCompaniesUnavailable` (503, new) | no parameter: the companies cannot be read for now, or too many requests wait for them, `Retry-After` says when to ask again |

Rules:

- **Their provider, never Foundry (AC-02).** The sign-in is the code flow of the internal one, with the same client identifier
  and the same key, at the provider the issuer of the company announces; Foundry keeps no account and no password.
- **A company just declared (Q5).** Its issuer is known without a restart, on every replica.
- **The provider speaks for its issuer alone.** A discovery document that announces another issuer than the one declared is
  refused; the tokens are checked for that issuer, with its keys and the audience of Foundry.
- **Never the network of Foundry.** Foundry reaches a provider declared only at a public address, by `https`, without
  following a redirection.
- **The issuer, then the group or the administrator.** An identity of the issuer of a company is a person of that company when
  its groups name `partner:<slug>`, or when it is the administrator declared; anyone else of that issuer is nobody's. None of
  its groups is ever read as an internal team.
- **The administrator by their e-mail (Q3).** The person whose claim `email` is the address declared, whatever its case, is
  the administrator of the company; not when the provider says the address is not verified (`email_verified`).
- **The session is of one company.** It is renewed and ended at the provider of the company, and over as soon as the platform
  no longer knows the company or its issuer.
- **A partner is never internal, even gone.** Foundry marks the identity of a partner when it validates it, a mark no token can
  carry: once the company is no longer known, the person is nobody's, never a member of an internal team.
- **Not knowing is not « none ».** A list of the companies that cannot be read ends no session and forgets no company: a
  replica that never read it answers `PartnerCompaniesUnavailable` (503), never as to a stranger (401).
- **A company taken off the list** is refused within a minute, on every replica.
- **A session its provider cannot renew** ends eight hours after the sign-in, however used. The others are renewed at their
  provider after a minute at the earliest and an hour at the latest, whatever lifetime it announces.
- **No guessing at will (NFR-07).** The open addresses that name a company answer one client 120 times a minute, then
  `TooManyRequests` (429); the way back from a provider is counted apart. Among those that wait for the companies to be read, a
  hundred at most wait at once at each of the two addresses, the portal and its sign-in, for all clients together; the next ones
  answer `PartnerCompaniesUnavailable` (503). Checking a bearer token or a session never counts among them.
- **A sign-in not completed** brings the person back to the address of the portal, which says so.

## Open the portal at its address

Context: Catalogue. Trigger: a person signed in opens the address of a portal (`GET /api/partner/portals/{company}`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPartnerPortal` (new) | `Company: text`, as the address names it |
| Reads | Port | `IUserAuthorization.PartnerCompany` | the company of the caller |
| Reads | Gateway | `IRecentPartnerCompaniesGateway.ReadRecent` | the name of the company, for a person of it alone |
| Outcome | Read Model | `PartnerPortalViewModel` | `Company`, `Name` |
| Refusal | Exception | `PageNotFound` (404) | no parameter: any address but the one of the caller's own company |
| Refusal | Exception | `PartnerCompaniesUnavailable` (503) | no parameter: the companies cannot be read for now, or too many requests wait for them, `Retry-After` says when to ask again |

Rules:

- **No enumeration (AC-03, NFR-07).** The portal of another company and the one of a company that does not exist answer the same
  404, byte for byte, « Page introuvable », and name no company. No route lists the companies to a partner.
- **Only the exact address names a company.** Signed out, the address of a portal names its company, so that its people know
  where they sign in; any other one answers the same 404.
- **The role shows (AC-02).** The administrator of the company sees « rôle : administrateur » on the portal; the catalogue of the
  portal (`GET /api/partner/catalogue`) says it with `administrator`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Declare a partner company | #604 AC-01, AC-04; Q1, Q2, Q4 |
| List the partner companies | #604 AC-01, AC-04; Q4 |
| Sign in at the provider of the company | #604 AC-02; Q3, Q5 |
| Open the portal at its address | #604 AC-02, AC-03 |

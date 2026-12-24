# Partner companies welcomed by their federated identity

An administrator of the instance declares a partner company, with the OIDC issuer that federates its people and the e-mail
address of its administrator, by a decision traced with who made it and when. From then on, without a restart, a person of
that company signs in at their own provider, « Se connecter avec Lumen Bank », and arrives on the portal of their company,
without an account or a password in Foundry. The address of the portal of another company answers exactly as the one of a
company that does not exist (NFR-07). An administrator then changes the company, its administrator, its issuer, its name or the
address of its portal, or withdraws it, by decisions the journal keeps; the access follows within a minute. Exported to a file
before it leaves, a company comes back from that file with its declaration, and with its openings for each owner team to confirm.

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
    ChangePartnerCompany : an administrator of the instance changes its administrator, its issuer, its name or the address of its portal
    WithdrawPartnerCompany : an administrator of the instance withdraws a company, whose access is cut
    ImportPartnerCompany : an administrator of the instance declares a company from its file and proposes its openings
  section Query
    ExportPartnerCompany : the file of a company and of the APIs open to it
    ReadPartnerCompanyImport : what became of each API of the file
    ListPartnerCompanies : the « Entreprises partenaires » of the Administration and their journal
    ReadPartnerSignIn : the company whose portal is at an address, before anyone is signed in
    ReadPartnerPortal : the portal of the caller's company at its own address, PageNotFound at any other
  section Read Model
    PartnerCompanies : the companies the settings seed and those the journal leaves, one per name, one per address and one per issuer
```

## Declare a partner company

Context: Catalogue. Trigger: an administrator of the instance fills « Entreprises partenaires » in the Administration
(`POST /api/admin/partner-companies`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DeclarePartnerCompany` (new) | `Id: PartnerDeclarationId` (new, given by the entry point), `Company: FederatedCompany` (new: `Company: PartnerCompany`, whose slug comes from its name, `Federation: PartnerFederation` (new: `Issuer: PartnerIssuer` (new), `Administrator: PartnerAdministrator` (new, an e-mail address))), `By: PartnerDecider` (the name of the caller) |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | the administrators of the instance alone |
| Reads | Setting | `IPartnerIssuerSettings.Rules` (new) | `PartnerDeclarationRules` (new): the internal issuers, the one of the instance and the one of the caller, whether `http` is allowed (a test instance), and what a name may be |
| Reads | Gateway | `IPartnerCompaniesGateway.Read` (new) | `PartnerCompanies` (new): the companies seeded and declared |
| Reads | Clock | `TimeProvider` | the instant of the declaration |
| State change | Journal | `IPartnerCompanyJournalGateway.Record` (new) | `PartnerCompanyDecision`: what the decision makes of the company (`PartnerCompanyChange`: from nothing to what is declared) and its `PartnerSignature` (identifier, who, when). `<foundry.decisions.directory>/.catalogue/partner-companies.jsonl`, one line per decision, appended; or one row of `partner_companies` in the database of the state (SQLite or PostgreSQL); never rewritten |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone but an administrator of the instance |
| Refusal | Exception | `PartnerIssuerReserved` (422, new) | « cet émetteur est réservé à l'interne »: the issuer is an internal one |
| Refusal | Exception | `PartnerIssuerTaken` (409, new) | `[company]`: the issuer already federates another company |
| Refusal | Exception | `PartnerCompanyAlreadyDeclared` (409, new) | `[company]`: a company of this name, read as a slug, is already seeded or declared |
| Refusal | Exception | `PartnerPortalAddressTaken` (409) | `[company]`: another company has, or had, its portal at the address the name gives |
| Refusal | Exception | `PartnerIssuerUnreadable`, `PartnerAdministratorUnreadable`, `PartnerCompanyNameUnreadable` (422, new) | the issuer is no `https` address without credentials, query nor fragment; the administrator is no e-mail address; the name holds no letter nor digit, is longer than 100 characters or holds one nobody sees |

Rules:

- **The administrator of the instance alone (Q1).** No team declares a company; the declaration is traced with the name of
  the administrator.
- **Never an internal issuer (AC-04, Q2, principle 7).** Otherwise the people of the instance would be taken for a partner's.
  Nothing is kept on a refusal, and the company is not listed.
- **One issuer, one company.** An issuer is compared as an address, whole, never by its start: the case of the host, the
  default port, a final slash do not make another issuer; another path does.
- **A name people can read.** 100 characters at most, no control character, no line break and none that changes the way the text is
  read: the rule of a name typed, changed or imported, asked of what is decided and not of what the journal keeps, so that a
  company declared before it stays as it is.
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
| Outcome | Read Model | `PartnerCompaniesViewModel` (new) | `Companies` (`Company`, `Name`, `Address`, `Issuer`, `Administrator`, `DeclaredBy`, `DeclaredAt`, `ChangedBy`, `ChangedAt`, `Revision`, `OpenApis`), by name; no administrator, nobody, no date and no revision for a seeded one. `Decisions` (`By`, `At`, `Company`, `Kind`, `Changes`: `Subject`, `From`, `To`), the most recent first |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IKeptPartnerDecisionsGateway.Read` | the APIs open to each company, counted as the pass of its view does; no number (`OpenApis` empty) when either cannot be read, the companies being listed all the same |

Observed: « Lumen Bank », `https://login.lumenbank.example`, marc.roy@lumenbank.example, « déclarée par Nadia le 2027-01-06 »;
« amorcée par les réglages de la plateforme » for a seeded one; once changed, « modifiée par Nadia le 2027-02-03 ».

## Change a partner company

Context: Catalogue. Trigger: an administrator of the instance chooses « Modifier » on the line of a company and saves its form
(`PUT /api/admin/partner-companies/{company}`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ChangePartnerCompany` | `Id: PartnerDeclarationId`, `Read: PartnerCompanyRead` (the slug, and the revision: the last decision about the company when it was read), `Form: PartnerCompanyForm` (`Name`, `Address: PortalAddress`, `Federation: PartnerFederation`), `By: PartnerDecider` |
| Reads | Port, setting, gateway, clock | those of the declaration | |
| State change | Journal | `IPartnerCompanyJournalGateway.Record` | `PartnerCompanyDecision`: from what the company was to what it is; one more line, `kind` being `change` |
| Refusal | Exception | those of the declaration | `NotAnAdministrator`, `PartnerIssuerReserved`, `PartnerIssuerTaken`, `PartnerCompanyAlreadyDeclared`, `PartnerPortalAddressTaken`, `PartnerIssuerUnreadable`, `PartnerAdministratorUnreadable`, `PartnerCompanyNameUnreadable` |
| Refusal | Exception | `PartnerPortalAddressUnreadable` (422) | no parameter: the address is no slug |
| Refusal | Exception | `PartnerCompanyUnknown` (404) | `[company]`: no company of this slug |
| Refusal | Exception | `PartnerCompanySeeded` (409) | `[company]`: the settings of the platform declare it, and change or withdraw it there |
| Refusal | Exception | `PartnerCompanyChanged` (409) | `[company]`: a decision was made about it since it was read |

Rules:

- **The rules of the declaration.** What the change gives the company is admitted as a declaration is, in the same place
  (`PartnerDeclarationRules.Admit`, `PartnerCompanies.Admit`); what it had already stays its own.
- **The identifier is fixed.** The slug of the declaration names the company in its openings, in the group `partner:<slug>`
  and in the callback at its provider, whatever its name and the address of its portal become.
- **An address leads on.** The former addresses of a portal stay its own and lead to the present one as long as the company is
  a partner; no other company takes them.
- **Only another issuer disconnects.** The sessions and the tokens of the former issuer are refused within a minute, on every
  replica; another administrator changes the role; another name or address disconnects no one.
- **An issuer put back brings nothing back.** What began before the issuer in force began to federate the company is over, a
  session as a token, even when that issuer had federated it before: the person signs in again.
- **Another administrator moves the role, not the person.** The former one is no longer « administrateur »; they find nothing
  more when they were known by their e-mail alone, but still enter as any person of the company when their provider gives them the
  group `partner:<slug>`. Foundry holds no account: only that provider takes a person off. The form says so under the field.
- **No one overwrites what they did not read.** A form carries the revision it was filled from; the store checks again when it
  records.
- **Nothing changed, nothing traced.**
- **What cannot be applied closes.** A complete line of the journal that names a company but cannot be applied may have been its
  withdrawal: the company is closed, and so stays for the lines after it, until a declaration begins another partnership. A line
  that names none fails the reading (`PartnerCompaniesUnavailable`), since any company may be concerned. The last line of the
  file, torn by a crash, was never acknowledged: it is skipped.

## Withdraw a partner company

Context: Catalogue. Trigger: an administrator of the instance chooses « Retirer », then « Retirer Lumen Bank » in the window that
says how many APIs the company loses (`DELETE /api/admin/partner-companies/{company}?revision=`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `WithdrawPartnerCompany` | `Id: PartnerDeclarationId`, `Read: PartnerCompanyRead`, `By: PartnerDecider` |
| Reads | Port, gateway, clock | `IUserAuthorization.RequireAdministrator`, `IPartnerCompaniesGateway.Read`, `TimeProvider` | |
| State change | Journal | `IPartnerCompanyJournalGateway.Record` | `PartnerCompanyDecision`: from what the company was to nothing; one more line, `kind` being `withdrawal` |
| Refusal | Exception | `NotAnAdministrator` (403), `PartnerCompanyUnknown` (404), `PartnerCompanySeeded`, `PartnerCompanyChanged` (409) | as for a change |

Rules:

- **Never held back by what it counts.** When the number of APIs open to the company cannot be read, the window says so and the
  withdrawal stays possible.
- **Nothing left to find (NFR-07).** Within a minute its sessions and its tokens are refused, and its addresses, former ones
  included, answer as the one of a company that never was.
- **The past stays readable.** The journals go on naming the company by the last name it had.
- **Declared again, it starts from nothing.** It is another partnership under the same slug: `PartnerCompanyId` also names the
  withdrawal it follows (`lumen-bank~<withdrawal>`), and every opening, view, mask and session carries it, so that none of the
  former partnership is read as its own. A token issued before it was declared again is refused.
- **The settings win.** A company the settings seed later under the same slug, or with the same issuer, hides the one declared as
  long as the setting is there; at an address a declared company had moved to, the seeded one answers.

## Export a partner company

Context: Catalogue. Trigger: an administrator of the instance chooses « Exporter » on the line of a company
(`GET /api/admin/partner-companies/{company}/export`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ExportPartnerCompany` (new) | `Company: text`, the slug |
| Reads | Port | `IUserAuthorization.RequireAdministrator`, `TeamSpaces` | the administrators of the instance alone; their teams, for the private APIs they see |
| Reads | Gateway | `IPartnerCompaniesGateway.Read`, `IKeptCatalogueGateway.Read`, `IKeptPartnerDecisionsGateway.Read` | the company, the APIs and the openings |
| Outcome | Read Model | `PartnerCompanyExport` (new), written by `IPartnerCompanyFilesGateway` (new) | the document of `schemas/partner-company.v1.json`: `schemaVersion`, `company` (`id`, `name`, `address`, `issuer`, `administrator`), `openings`, the names of the APIs open to it, and `unnamedOpenings`, the number of the others |
| Refusal | Exception | `NotAnAdministrator` (403), `PartnerCompanyUnknown` (404), `PartnerCompanySeeded` (409) | a company the settings seed has no declaration to export |
| Refusal | Exception | `CatalogueNotReadYet` (503, new) | no parameter: before the first pass of the catalogue, the file would say that no API is open |

Rules:

- **What the partner was, and nothing else.** No key, no traffic, no name of a person of an internal team, no journal.
- **What the administrator does not see is counted, never named (A5.2).** An API private to a team they are not of, and one the
  catalogue does not hold that day (being imported again in Microcks, for instance), are counted in one number, in the file and on
  the screen: two numbers would tell an API made private from one that left.
- **The file is theirs.** It holds the e-mail address of a person: Foundry neither keeps nor logs it, no cache stores the answer
  (`no-store`), and its name is made of the slug alone, `partner-lumen-bank.json`.

## Import a partner company

Context: Catalogue. Trigger: an administrator of the instance chooses « Importer », then the file, in « Entreprises partenaires »
(`POST /api/admin/partner-companies/import`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ImportPartnerCompany` (new) | `Id: PartnerDeclarationId`, `File: bytes`, `By: PartnerDecider` |
| Reads | Port, setting, gateway, clock | those of the declaration, `IPartnerCompanyFilesGateway.Read`, `IKeptCatalogueGateway.Read` | what the file says; the APIs the administrator sees, and the teams that own them |
| State change | Journal | `IPartnerCompanyJournalGateway.Record` | `PartnerCompanyImport` (new): the declaration, and `ProposedOpenings` (new), each API with its owner teams, in one line |
| Outcome | Read Model | `ReadPartnerCompanyImport` (new): `PartnerCompanyImportViewModel` | `Name`, `Awaiting`, `Decided`, `WithoutOwner`, `NotFound`, the names of the APIs of the file, and `Unnamed`, the number it holds; `imported` is `null` in the answer when it cannot be read |
| Refusal | Exception | `PartnerFileTooLarge` (413, new) | `[kibibytes]`: the largest file read, 256 KiB |
| Refusal | Exception | `PartnerFileUnreadable` (422, new) | no parameter: no JSON of this format, a key unknown, missing or twice, an API twice |
| Refusal | Exception | `PartnerFileVersionUnknown` (422, new) | `[version]`: the version of the file, which this instance does not read |
| Refusal | Exception | those of the declaration, `PartnerPortalAddressUnreadable`, `CatalogueNotReadYet` | as at the declaration |

Rules:

- **The rules of the declaration.** The company of the file is admitted where any declaration is (`PartnerDeclarationRules.Admit`,
  `PartnerCompanies.Admit`), its slug and its address both free. It keeps the slug it had, so that the group `partner:<slug>` and
  the callback at its provider stay right after another name.
- **All or nothing.** The declaration and the openings proposed are one line of the journal: a refusal keeps nothing, and of two
  administrators importing at once one is refused. The same file twice is `PartnerCompanyAlreadyDeclared`.
- **Made, it is never told as refused.** Once the line is written the answer says the company is imported, even when what became of
  its APIs cannot be read; the screen reads the companies again after any answer, a refusal or one lost on the way included.
- **Decided already is not awaiting.** An API its team answered for before the result was read, or that a company taken off the
  settings takes back as it had it, is told as decided.
- **It opens nothing.** Each opening awaits its owner team
  ([Answer an opening an import proposed](../partner-openings/README.md#answer-an-opening-an-import-proposed)).
- **No oracle (A5.2, NFR-A02).** An API private to a team the administrator is not of and one that does not exist are told alike,
  « introuvable au catalogue, non reprise », and neither is proposed. An API no team owns is told apart: nobody could confirm it.
- **What was only counted is only recalled.** The file cannot say which APIs it counts: the result says how many, for
  their teams to open again themselves.

Observed: « Lumen Bank est importée », « acme-payments : à confirmer par son équipe », « acme-orders : introuvable au
catalogue, non reprise ».

## Sign in at the provider of the company

Context: Shared (security), entry point. Trigger: a person opens the address of the portal of their company
(`#portal/lumen-bank`), signed out (`GET /api/partner/portals/{company}`), then chooses « Se connecter avec Lumen Bank »
(`GET /bff/partners/{company}/login`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPartnerSignIn` (new) | `Company: text`, as the address names it |
| Reads | Gateway | `IRecentPartnerCompaniesGateway.ReadRecent` (new) | the companies, read a second ago at most |
| Outcome | Read Model | `PartnerPortalViewModel` (new) | `Company`, `Name`, `Address` (the present one, which a former one leads to); the entry point adds the address of the sign-in |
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
  replica that never read it, or whose last reading is a minute old, answers `PartnerCompaniesUnavailable` (503), never as to a
  stranger (401). Signing out needs no fresh identity, and the texts of the screens are nobody's: both still answer.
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
| Outcome | Read Model | `PartnerPortalViewModel` | `Company`, `Name`, `Address` |
| Refusal | Exception | `PageNotFound` (404) | no parameter: any address but those, present and former, of the caller's own company |
| Refusal | Exception | `PartnerCompaniesUnavailable` (503) | no parameter: the companies cannot be read for now, or too many requests wait for them, `Retry-After` says when to ask again |

Rules:

- **No enumeration (AC-03, NFR-07).** The portal of another company and the one of a company that does not exist answer the same
  404, byte for byte, « Page introuvable », and name no company. No route lists the companies to a partner.
- **Only the exact address names a company.** Signed out, the address of a portal, present or former, names its company, so that its people know
  where they sign in; any other one answers the same 404.
- **The role shows (AC-02).** The administrator of the company sees « rôle : administrateur » on the portal; the catalogue of the
  portal (`GET /api/partner/catalogue`) says it with `administrator`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Declare a partner company | #604 AC-01, AC-04; Q1, Q2, Q4 |
| Change a partner company | #867 AC-01, AC-02, AC-03, AC-07, AC-08, AC-09, AC-10 |
| Withdraw a partner company | #867 AC-04, AC-05, AC-07 |
| Export a partner company | #884 AC-01, AC-06 |
| Import a partner company | #884 AC-02, AC-04, AC-05, AC-06; Q1 |
| List the partner companies | #604 AC-01, AC-04; Q4; #867 AC-01, AC-04, AC-06 |
| Sign in at the provider of the company | #604 AC-02; Q3, Q5 |
| Open the portal at its address | #604 AC-02, AC-03; #867 AC-04, AC-09 |

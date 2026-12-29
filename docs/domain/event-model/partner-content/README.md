# Open part of an API at the partner portal

A person of a partner company reads, for each API open to their company, the open part of it: its operations, the fields
of the request and of the responses of each with their type and rules, and its verified examples, each « relu par l'équipe propriétaire le … »;
in a page of the « Portail partenaires », in Markdown for an agent, and in a text index of the portal. Nothing internal
goes out: no traffic, no divergence, no audit, no owner team, no repository, no reviewer, no dictionary, no provenance
(FR-607, FR-104, FR-201, FR-202, NFR-02, principle 7).

Contexts: [Catalogue](../catalogue.md), which writes the open part into the view of each partner company in the same pass
that writes the view ([Openings of an API to partner companies](../partner-openings/README.md)), from the operations it
keeps per API ([Operation page](../operation-page/README.md)) and the examples of its catalogue entry
([Delivered examples](../delivered-examples/README.md)); the Markdown and the index reuse the words and the blocks of the
internal Markdown ([Agent context](../agent-context/README.md)) through the port `IOperationContextWording`. PRD: FR-607,
FR-104, FR-201, FR-202, NFR-02.

```mermaid
timeline
  title Open part of an API at the partner portal
  section Command
    ProjectPartnerCatalogues : the pass writes, for each API open to a company, its operations and its verified examples
  section Query
    ReadPartnerApi : the page of an API open to the company, with its operations
    ReadPartnerOperation : the page of one of its operations, its accesses, its fields, its responses and its verified examples
    WritePartnerOperationContext : the same page in Markdown for an agent
    WritePartnerIndex : the index of the portal of the company, for an agent
  section Read Model
    PartnerView : the view of one company and the open part of each API in it
```

## Write the open part into the view of each company

Context: Catalogue. Trigger: the pass that writes the view of each partner company (`ProjectPartnerCatalogues`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectPartnerCatalogues` | `Pass: PassId` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the APIs, their version in force and their examples (`ApiExamples`) |
| Reads | Gateway | `IKeptApiOperationsGateway.Read` | the description of the operations of each API (`CatalogueOperationDescription`) |
| State change | Read Model | `PartnerView` (new) | `Catalogue: PartnerCatalogue`, `Contents: list of PartnerApiContent` (new: `Api: ApiName`, `Contract: CatalogueOperationDescription`, `Examples: PartnerExamples`) |
| Domain | Value object | `PartnerExamples` (new), `PartnerExample` (new) | the verified examples of the API (`DeliveredApiExample.Verified`) but those the traffic gave (`DeliveredApiExample.Observed`), each its name, its operation, its answer (nominal or error, status, technique) and the day of its last review, never who |
| Writes | Gateway | `IPartnerCatalogueStoreGateway.Write` | `.catalogue/partners/<slug>.json` whole, or the row of the company in `partner_catalogues`: each API with its operations (key, name, group, description, accesses, fields, responses with their fields) and their examples |

Rules:

- **Only what is open.** The open part of an API is written only into the view of a company it is open to; an API
  private to its owner team (A5.2) never is, opened or not (Q3).
- **Only verified examples (Q2).** An example goes out only once a person reviewed it and its last replay passed; an
  automatic example, one never reviewed, or one whose last replay failed never does.
- **Nothing of the traffic.** An example the observed traffic gave (technique `traffic`) never goes out, verified or not:
  its values come from the calls of the teams, and a partner sees nothing of the traffic (FR-607, principle 7).
- **Never without its examples meanwhile.** The pass of the catalogue keeps the examples of an API whose version did not
  change until it reads them again: a view written during that pass holds them.
- **By a white list (Q4).** The document of a company is written from stored records that name each field it holds; the
  test of non-leakage reads every member of the document, in a file and in the database, against that list.
- **Without what is masked.** What the owner team masks from the partners, an operation, a field or an example, is not
  written, nor any text that names it ([Masks on an API for its partners](../partner-masks/README.md)).
- **Without a text that names the inside.** Each text of the contract is judged for each company by the names it may not read,
  as a guide is ([Change notices](../partner-changes/README.md)): the descriptions of the API, of an operation, of a response
  and of a field, the licence, the group, the accesses, the values, the pattern, the format, the unit, the default value and the
  example of a field, and the name of a verified example. One that names a team, a service, a repository, an API not open or another
  company is left out whole, for this company alone; a name the open API bears itself, in a path, an operation or a field shown of a
  request or of a response, withholds nothing. The « public » view is judged alike ([API visibility](../api-visibility/README.md)). A path, an `operationId`, the name of a field, a status, a type and a bound stay: they make
  the contract, and the owner team masks or renames them. While the names cannot be read, no text goes out; the operations and
  the fields stay, and the next pass that reads the names gives the texts back.
- **An older document.** A view written before the open part lists the APIs open to the company with no operation, and
  their operations answer « Page introuvable », until the next pass writes it again.

## Read the open part of an API

Context: Catalogue. Trigger: `GET /api/partner/apis/{name}`, `GET /api/partner/apis/{name}/operations/{operation}`, a
person of a partner company alone (`NotAPartner`, 403, for anyone else).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPartnerApi`, `ReadPartnerOperation` (new) | `Api: text`; `Api: text`, `Operation: text` |
| Reads | Port | `IUserAuthorization.PartnerCompany` | the company of the caller |
| Reads | Gateway | `IKeptPartnerCataloguesGateway.Read` | `PartnerView` of that company, none before the first pass |
| Outcome | Read Model | `PartnerApiPageViewModel` (new), `PartnerOperationViewModel` (new) | `Name`, `Version`, `VerifiedAt`, `Description`, `Operations` (`Operation`, `Key`, `Group`); `Api`, `Version`, `VerifiedAt`, `Operation`, `Key`, `Group`, `Description`, `Fields`, `Examples` (`Example`, `Kind`, `Status`, `Technique`, `ReviewedAt`) |
| Refusal | Exception | `PageNotFound` (404) | no parameter: an operation the API does not have, or of an API not open, exactly as an API that exists nowhere |

## Write the open part for an agent

Context: Catalogue. Trigger: `GET /api/partner/apis/{name}/operations/{operation}.md` (`text/markdown`) and
`GET /api/partner/llms.txt` (`text/plain`, the format of llmstxt.org), a person of a partner company alone (Q1): nothing
of it is anonymous.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `WritePartnerOperationContext` (new), after `ReadPartnerOperation` | `Page: PartnerOperationViewModel`, `Language: text` |
| Trigger | Query | `WritePartnerIndex` (new) | `Language: text` |
| Reads | Port | `IOperationContextWording` | the words of the page in the language asked |
| Reads | Port, Gateway | `IUserAuthorization.PartnerCompany`, `IKeptPartnerCataloguesGateway.Read`, `IPartnerCompaniesGateway.Read` | the index: the company of the caller, its view and its name |
| Outcome | Text | Markdown, Index | the page in Markdown: the API, the operation, its accesses, its fields, its responses, its verified examples, each text of the contract in a fenced block announced « Texte du contrat »; the index: each API open to the company with the link to the Markdown of each operation |

Rules:

- **An operation without operationId.** It is named by its verb and path (« GET /refunds »), its « / » escaped in the
  segment of the address (« GET%20%2Frefunds.md »), as on the internal portal.
- **The same as the page.** The Markdown writes what the page shows, with the words of the page, its days in UTC in both; the index points only
  to the Markdown of the operations open to the company.
- **Reviewed by the owner team.** An example reads « relu par l'équipe propriétaire le 2027-01-05 », never the name of
  the person.

Observed: at `#partners/<name>`, the page of an API lists « Opérations », each a link to its page with its key and its
group. At `#partners/<name>/<operation>`, « Retour à acme-payments », the operation, its API with « version 2.3.0 » and
« vérifiée le … », its key, its group, « Champs de la requête » (« Champ », « Type », « Règle »), « Réponses », once a
pass read them, « Exemples vérifiés »,
each « nominal · technique : valeurs limites · relu par l'équipe propriétaire le 2027-01-05 », and « Markdown pour un
agent », which shows the same page in Markdown, read with the session of the page, and « Télécharger refunds.create.md »;
« Page introuvable » for an operation unknown or of an API not open, without its name.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Write the open part into the view of each company | #594 AC-01, AC-02, AC-05; Q2, Q3, Q4; FR-607 (no example of the traffic) |
| Read the open part of an API | #594 AC-01, AC-02, AC-05; Q1, Q3; #1023 AC-05; #1030 AC-05; #1024 Q3 |
| Write the open part for an agent | #594 AC-03, AC-04; Q1 |

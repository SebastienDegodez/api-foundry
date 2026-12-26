# Trusted forges

An administrator of the instance declares the organisation of Azure DevOps whose pipelines Foundry will trust. GitHub signs the tokens of
all its workflows as one issuer, which Foundry knows from its settings. Azure DevOps has one issuer for each organisation, so somebody has
to say which one is theirs.

**For now, declaring an organisation opens nothing: no route of Foundry accepts a token of these pipelines.**

Context: [Access](../access.md). PRD: EP-007, principle 7.

```mermaid
timeline
  title Trusted forges
  section Command
    DeclareForgeOrganisation : an administrator of the instance names an organisation and gives its identifier
    WithdrawForgeOrganisation : an administrator withdraws it
  section Query
    ListTrustedForges : an administrator reads the organisations and the journal
  section Read Model
    TrustedForges : what the journal of the declarations and the withdrawals makes of each organisation
```

## The issuer

The issuer of an organisation is an address: the one of the setting `foundry.azure-devops.pipelines-issuer`, `https://vstoken.dev.azure.com`
by default, then the identifier of the organisation. An administrator gives the identifier alone, a GUID; nobody types an address, and
Foundry never reads one in a token. The identifier is in the list of organisations that Azure DevOps lets an administrator download, from
« Organization settings », « Microsoft Entra ID ».

Foundry asks the issuer once, when the organisation is declared: its OpenID Connect discovery document, then the keys this document names.
It follows no redirection, waits five seconds for each answer and reads one mebibyte of it at most. It reaches the public network only, by
`https`. A simulated issuer on the loopback interface is reached by `http`.

| What answers | Refusal | What the administrator reads |
| --- | --- | --- |
| nothing is published there (404, 410) | `ForgeOrganisationNotFound` (422) | « Organisation not found » |
| a document whose `issuer` is another address, no key that signs, a redirection, a page | `ForgeIssuerMismatch` (422) | what answers is not the issuer of this organisation |
| no answer in time, no network, a proxy that refuses, a failure of the server | `ForgeIssuerUnreachable` (503) | nobody knows yet whether this organisation exists |

A refusal keeps nothing.

## Declare

Trigger: `POST /api/admin/trusted-forges`, body `{ "name": "contoso", "organisation": "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913" }`, zone
« Trusted forges » of the Administration.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DeclareForgeOrganisation` (new) | `Id: RoleDecisionId` (given by the entry point), `Organisation: TypedForgeOrganisation` (new): the name and the identifier as typed |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | the right of an administrator of the instance |
| Reads | Port | `IPersonSignedIn` | the name of the person |
| Reads | Port | `IForgeIssuersGateway.Require` (new) | the issuer of the organisation, and its keys |
| State change | Journal | `IForgeTrustJournalGateway.Record` (new) | `ForgeTrustDecision` (new): the declaration, the organisation, who and when |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone who does not administer the instance, a person of a partner company included |
| Refusal | Exception | `WebSignInRequired` (403) | an agent, or an identity that does not come from the web page; a personal token is refused before (`PersonalTokenNotAccepted`) |
| Refusal | Exception | `ForgeOrganisationIdUnreadable`, `ForgeOrganisationNameUnreadable` (422, new) | the identifier is no GUID; the name holds no letter nor digit, is too long, or hides a character |
| Refusal | Exception | `ForgeOrganisationAlreadyDeclared` (409, new) | this identifier is declared, whatever the name; the refusal gives the one it has |
| Refusal | Exception | `ForgeOrganisationNameTaken` (409, new) | another identifier has this name |
| Refusal | Exception | `ForgeOrganisationNotFound`, `ForgeIssuerMismatch` (422), `ForgeIssuerUnreachable` (503) (new) | see [the issuer](#the-issuer) |
| Refusal | Exception | `TrustedForgesUnreadable` (503, new) | the journal cannot be read |

Rules:

- **The identifier is what Foundry trusts; the name only helps people.** Foundry cannot check the name. Two organisations never have the
  same one, whatever its case, so that nobody withdraws the wrong one.
- **One decision at a time.** The issuer is asked while the journal is free, and the organisation is checked again when the decision is
  written. Of two administrators who declare the same one at once, one declares it, and the other reads that it is declared.
- **To change a name, withdraw then declare again.** Both stay in the journal.

## Withdraw

Trigger: `DELETE /api/admin/trusted-forges/{organisation}`, by its identifier (`WithdrawForgeOrganisation`), after a confirmation on the
page. The issuer is not asked: an organisation that no longer exists can always be withdrawn. One that is not declared, or no longer is,
answers `ForgeOrganisationNotDeclared` (404). The withdrawal counts on every replica from the next reading on.

## Read

Trigger: `GET /api/admin/trusted-forges`. The answer (`TrustedForgesViewModel`) holds the organisations in force, by name, each with its
forge, its identifier, the address of its issuer, who declared it and when; and the journal, the most recent decision first. Only an
administrator of the instance signed in to the web page reads it.

## Storage

| Storage | Decisions |
| --- | --- |
| Files | `.access/trusted-forges.jsonl`, appended |
| SQLite, PostgreSQL | table `trusted_forge_decisions` |

A journal that cannot be read, or that holds one line this version does not understand, trusts nobody: skipping a withdrawal would trust
its organisation again. The log says it once.

## Limits

- Foundry asks the issuer when the organisation is declared, not after. One deleted later stays in the list until an administrator
  withdraws it.
- The address of the issuer is built when the list is read: changing the setting changes it for every organisation declared.
- Azure DevOps Server is not covered: only the organisations of Azure DevOps have the identifiers and issuers above.

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| An organisation declared is listed with its issuer and who declared it, and the journal keeps it | EP-007 | #903 AC-01 |
| Only an administrator of the instance declares, withdraws or reads | EP-007, principle 7 | #903 AC-02 |
| An organisation no issuer answers for is refused, and nothing is kept | EP-007 | #903 AC-03 |
| An organisation withdrawn leaves the list, and the journal keeps the withdrawal | EP-007 | #903 AC-04 |

# Trusted forges

An administrator of the instance declares the organisation of Azure DevOps whose pipelines Foundry will trust. GitHub signs the tokens of
all its workflows as one issuer, which Foundry knows from its settings. Azure DevOps has one issuer for each organisation, so somebody has
to say which one is theirs.

**Declaring an organisation opens no contract by itself.** It lets Foundry recognise one kind of pipeline: that of an SDK repository of Azure
DevOps an administrator gave to Foundry. On the default branch of that repository, it reads the contract of its API, and nothing else.

Context: [Access](../access.md). PRD: EP-007, principle 7.

```mermaid
timeline
  title Trusted forges
  section Command
    DeclareForgeOrganisation : an administrator of the instance names an organisation and gives its identifier
    WithdrawForgeOrganisation : an administrator withdraws it
  section Query
    ListTrustedForges : an administrator reads the organisations and the journal
    IdentifyPipelineIssuer : a pipeline presents a token, Foundry looks for the organisation it names
  section Read Model
    TrustedForges : what the journal of the declarations and the withdrawals makes of each organisation
```

## The issuer

The issuer of an organisation is an address: the one of the setting `foundry.azure-devops.pipelines-issuer`, `https://vstoken.dev.azure.com`
by default, then the identifier of the organisation. An administrator gives the identifier alone, a GUID; nobody types an address, and
Foundry never reads one in a token. For an organisation connected to Microsoft Entra ID, the identifier is in the list Azure DevOps lets
download, from « Organization settings », « Microsoft Entra ID ». For any other, it is the `instanceId` that
`https://dev.azure.com/{organisation}/_apis/connectionData` answers.

Foundry asks the issuer once, when the organisation is declared: its OpenID Connect discovery document, then the keys this document names.
It follows no redirection, waits five seconds for each answer and reads one mebibyte of it at most. It reaches the public network only, by
`https`. A simulated issuer on the loopback interface is reached by `http`.

| What answers | Refusal | What the administrator reads |
| --- | --- | --- |
| nothing is published there (404, 410) | `ForgeOrganisationNotFound` (422) | « Organisation not found » |
| a document whose `issuer` is another address, that names its keys out of the public network or cannot be read, no key that signs, a redirection, a page, any other answer (400) | `ForgeIssuerMismatch` (422) | what answers is not the issuer of this organisation |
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
| Refusal | Exception | `NotAnAdministrator` (403) | anyone who does not administer the instance, a person of a partner company and an agent included |
| Refusal | Exception | `WebSignInRequired` (403) | an identity that does not come from the web page; a personal token is refused before (`PersonalTokenNotAccepted`) |
| Refusal | Exception | `ForgeOrganisationIdUnreadable`, `ForgeOrganisationNameUnreadable` (422, new) | the identifier is no GUID; the name is none Azure DevOps takes for an organisation |
| Refusal | Exception | `ForgeOrganisationAlreadyDeclared` (409, new) | this identifier is declared, whatever the name; the refusal gives the one it has |
| Refusal | Exception | `ForgeOrganisationNameTaken` (409, new) | another identifier has this name |
| Refusal | Exception | `ForgeOrganisationNotFound`, `ForgeIssuerMismatch` (422), `ForgeIssuerUnreachable` (503) (new) | see [the issuer](#the-issuer) |
| Refusal | Exception | `TrustedForgesUnreadable` (503, new) | the journal cannot be read |

Rules:

- **The identifier is what Foundry trusts; the name only helps people.** Foundry cannot check that a name is the one of an identifier. It
  only takes a name Azure DevOps takes: letters of the English alphabet, digits and hyphens, a letter or a digit at both ends, 49 characters
  at most. Two organisations never have the same one, whatever its case, and two names never look alike by a space or an accent. The
  window that confirms a withdrawal also shows the identifier, so that nobody withdraws the wrong one.
- **One decision at a time.** The issuer is asked while the journal is free, and the organisation is checked again when the decision is
  written. Of two administrators who declare the same one at once, one declares it, and the other reads that it is declared. The decision has
  the time it is written at, not the time it was asked.
- **To change a name, withdraw then declare again.** Both stay in the journal.

## Withdraw

Trigger: `DELETE /api/admin/trusted-forges/{organisation}`, by its identifier (`WithdrawForgeOrganisation`), after a confirmation on the
page. The issuer is not asked: an organisation that no longer exists can always be withdrawn. One that is not declared, or no longer is,
answers `ForgeOrganisationNotDeclared` (404). The withdrawal counts on every replica from the next reading on.

## Read

Trigger: `GET /api/admin/trusted-forges`. The answer (`TrustedForgesViewModel`) holds the organisations in force, by name, each with its
forge, its identifier, the address of its issuer, who declared it and when; and the journal, the most recent decision first. Only an
administrator of the instance signed in to the web page reads it.

## Recognise a pipeline

Trigger: a call to one of the two routes of the [contract of an SDK repository](../client-generation/README.md#regenerate-an-sdk-repository),
with a token whose issuer begins with the address of the setting. The route of the [trusted pipelines](../trusted-pipelines/README.md) answers it
`PipelineNotTrusted` (404), and any other one 401.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `IdentifyPipelineIssuer` | `Issuer`: the address the token names, compared and never asked |
| Reads | Port | `ITrustedForgesGateway`, `IForgeIssuersGateway.AddressOf` | the journal, at each call; the address Foundry makes of each organisation in force |
| Refusal | Exception | `PipelineIssuerNotTrusted` | no organisation in force has this address |
| Then | Port | `IForgeKeysGateway.KeysOf` | the keys the issuer of that organisation publishes |

A token is accepted when all of this holds:

| What is checked | Against |
| --- | --- |
| `iss` | the address of an organisation declared and not withdrawn at this moment |
| signature (RS256) | the keys that issuer publishes |
| `aud` | `api://AzureADTokenExchange`, alone: Azure DevOps writes the same one in every token |
| `sub` | a pipeline (`p://`), not a service connection (`sc://`) |
| `exp`, `nbf`, `iat` | the time, one minute of tolerance; signed ten minutes ago at most, whatever its end |
| the organisation whose keys signed it, and `rpo_id` | the organisation that holds the SDK repository given for this API (`instanceId` of `connectionData`, read now) and the identifier of that repository, both the ones Foundry learnt at its first contract |
| `rpo_ref` | the default branch Azure DevOps gives for that repository now |
| `def_id` | the pipeline of `azure-pipelines-regenerate.yml` of that repository, looked for now by its file |

Rules:

- **One answer for every refusal.** An organisation nobody declared, one withdrawn, a wrong signature, another repository, another branch,
  another pipeline, a claim that is missing or badly written: the pipeline reads `SdkContractReserved` (403) and nothing more. The log of Foundry
  has the reason; for a repository, a branch or a pipeline, what the token names and what was expected.
- **The pipeline of an API [deleted from the catalogue](../api-deletion/README.md) reads that same answer**, as for an API that does not exist, and Azure
  DevOps is not asked for its repository. It reads again once the API is restored.
- **A withdrawal counts at the next call**, on every replica, though the token is still good.
- **What cannot be read is never an acceptance.** The keys or the journal unreadable answer 503. The keys of an issuer are read once for all the
  calls that wait for them, at most once a minute after an answer and once every ten seconds after a failure.
- **No address of a token is ever asked.** Foundry asks the issuer of an organisation declared, at the address it makes itself.

**The token is not made for this Foundry.** On GitHub, a workflow asks for a token that names this Foundry. Azure DevOps gives no choice of audience.
So a token that the pipeline of the same SDK repository asked for another service, on the default branch, is accepted here too, for ten minutes at
most and for the contract of that API alone. The other way round, Foundry receives a token that another service would accept if it trusts the same
pipeline: do not give that pipeline a wider trust elsewhere.

**Check it on a real pipeline before you rely on it.** Microsoft documents how a pipeline asks for its token, and neither `rpo_id`, `rpo_ref`, `def_id` nor the
other claims; it also says that the content of its tokens may change. These names and forms come from tokens published by others. Should one of them
differ, every pipeline is refused; none is let in.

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
- **The token does not say that what runs was merged.** Foundry refuses every pipeline but the one of `azure-pipelines-regenerate.yml`, those made of
  steps typed on the page included. Three people still read the contract without a merge: whoever may push on the default branch; whoever may
  edit that pipeline; and perhaps whoever may queue it, since the API of Azure DevOps takes a branch and a commit apart, and Microsoft does not
  say whether it refuses a commit that is not on that branch. Protect the branch, and keep *Edit build pipeline* and *Queue builds* of that pipeline to
  those who may read the contract.
- Two pipelines of the same file: Foundry knows the first one Azure DevOps lists, and refuses the other. Keep one.
- While the issuer of an organisation does not answer and Foundry does not hold its keys, a token that names it reads 503 where one of an organisation
  nobody declared reads 403: whoever sends tokens at that moment may guess which are declared.
- Foundry keeps the keys of an issuer up to twelve hours, and longer while it does not answer: a key Microsoft withdraws is good until then. To stop
  everything at once, withdraw the organisation.
- A token already presented is not remembered: it serves again until ten minutes after its signature.
- Microsoft retires these issuers on 1 July 2027 for the service connections (public cloud, applications of a single tenant or managed
  identities). It does not say what becomes of the tokens a pipeline asks for without a service connection, those Foundry accepts. The
  issuer that replaces them, `https://login.microsoftonline.com/<tenant>/v2.0`, is one for the whole tenant: Foundry does not know it, and
  the setting cannot name it, since the identifier of the organisation is always added.
- Azure DevOps Server is not covered: only the organisations of Azure DevOps have the identifiers and issuers above.

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| An organisation declared is listed with its issuer and who declared it, and the journal keeps it | EP-007 | #903 AC-01 |
| Only an administrator of the instance declares, withdraws or reads | EP-007, principle 7 | #903 AC-02 |
| An organisation no issuer answers for is refused, and nothing is kept | EP-007 | #903 AC-03 |
| An organisation withdrawn leaves the list, and the journal keeps the withdrawal | EP-007 | #903 AC-04 |
| The pipeline of another repository of the same organisation is refused, without content | EP-007, principle 7 | #904 AC-04 |
| A pipeline accepted before is refused once its organisation is withdrawn | EP-007, principle 7 | #904 AC-05 |

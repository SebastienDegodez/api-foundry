# Identity provider

An administrator of the instance reads which provider signs people in, and what it sends for them: their identifier, their name, their e-mail
and their groups. They then know how the groups of the company are written, and which one to give a role in a
[team space](../space-roles/README.md), without asking the operator.

Context: [Access](../access.md). PRD: A1.7.

```mermaid
timeline
  title Identity provider
  section Query
    ReadIdentityProvider : an administrator of the instance reads the provider and what it sent of them
```

## Read

Trigger: `GET /api/admin/identity-provider`, zone « Identity provider » of the Administration. The answer is never kept by a cache.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadIdentityProvider` | nothing: the person asks about themselves |
| Reads | Port | `IUserAuthorization.RequireAdministrator` | the right of an administrator of the instance |
| Reads | Port | `IReceivedIdentity` | the provider that gave the identity of the request, and the person as it names them |
| Answers | View model | `IdentityProviderViewModel` | `Provider`: kind, address, organisations; `Person`: identifier, name, e-mail, groups |
| Refusal | Exception | `NotAnAdministrator` (403) | anyone who does not administer the instance |

| Provider | Kind | Address | Organisations | Groups |
| --- | --- | --- | --- | --- |
| OpenID Connect | `oidc` | the issuer the identity names (`iss`), which may differ from the address Foundry reaches it at | none | the `groups` claim |
| GitHub, GitHub Enterprise Server | `github` | its web address | those whose members may sign in | the teams in these organisations, `organisation/team` |

Rules:

- **Read only.** The provider is set in the configuration of the instance ([deployment](../../../architecture/deployment.md)).
- **As received.** The groups are those Foundry read at the sign-in or at the last renewal of the session. Foundry does not ask the provider again
  for this page. What it did not send is said, never guessed; only a missing name is replaced by the user name.
- **Themselves alone, and no secret.** No route gives the identity of another person. The answer holds no token, no secret and no key, and Foundry
  keeps and logs nothing of it.
- **The provider of the person.** Inside Microcks, the person presents the token of Microcks: the zone shows the provider that issued it, and says
  that Microcks manages the sign-in.

## Limits

- An administrator is recognised by their group (`foundry.admin.group`) and by nothing else. When the provider sends no group at all, nobody
  administers the instance, so nobody reads here that no group was received: check the `groups` claim at the provider.

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| The type and the address of the provider are read, and nothing changes them | A1.7 | #1066 AC-01 |
| The identifier, the name, the e-mail and the groups are read as received | A1.7 | #1066 AC-02 |
| At GitHub, the admitted organisations and the teams in them are read | A1.2, A1.7 | #1066 AC-03 |
| Without any group, the zone says so | A1.7 | #1066 AC-04 |
| No secret in the answer, and a refusal for anyone but an administrator | A1.7 | #1066 AC-05 |

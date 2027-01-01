# Personal token for the command line

A person creates a token for one team space where they have a role, with the most it allows and a last day, then gives it to the
`foundry` CLI in `FOUNDRY_TOKEN`. They see it once: Foundry keeps only its fingerprint. At each call the token gives what it allows,
within what the person may do in that space at that moment, and nothing outside that space. They read when it last served, and revoke it;
the administrators of its space and of the instance do too. It lasts 90 days at most, sleeps when its person has not signed in for more
than 30 days, and makes at most 600 calls a minute. An administrator of the instance shortens the new ones, withdraws a permission, or
closes them all.

Context: [Access](../access.md). The entry point draws the token and recognises it; the security (`IUserAuthorization`) applies its
limits for every context. PRD: A6.1, A6.2, A6.3, A6.4, A3.3, NFR-A01, NFR-A04.

```mermaid
timeline
  title Personal token for the command line
  section Command
    CreatePersonalToken : a person signed in to the web page creates a token
    RefreshPersonReading : the person signs in again, or their session is renewed
    RecordTokenUse : a call made with a token is answered
    CountTokenCall, GiveBackTokenCall : a call comes with a token, or its token is not accepted
    RevokePersonalToken : the person, or an administrator, revokes a token
    DecideTokenPolicy : an administrator of the instance limits or closes the tokens
  section Query
    ListPersonalTokens : the person reads their tokens
    IdentifyTokenBearer : a call carries a token
    ListSpaceTokens : an administrator of a space reads its tokens
    ListInstanceTokens : an administrator of the instance reads them all
    ReadTokenPolicy : an administrator of the instance reads the limits and their journal
  section Read Model
    PersonalTokens : name, space, permission, last day, last use, revocation, never the token, and what the instance allows
    IssuedTokens : each token as above, and whose it is
    TokenPolicyJournal : open or closed, longest duration, permissions allowed, who decided and when
```

## Create a token

Trigger: `POST /api/my-tokens`, body `{ "name": "poste de Karim", "space": "checkout", "permission": "reading", "days": 30 }`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `CreatePersonalToken` (new) | `Id: PersonalTokenId`, `Fingerprint: TokenFingerprint` (both given by the entry point), what was typed: name, space, permission, days. Never the token |
| Reads | Port | `IPersonSignedIn` (new) | `PersonReading`: the issuer and identifier of the person, their name, their groups, their verified address, and when these were read; none for anything but the web page |
| Reads | Port | `IUserAuthorization.RequireTeamMember` | the person has a role in the space |
| Reads | Repository | `IPersonalTokenRepository.Of` | the tokens the person already has: those that cannot be read take no other one |
| Reads | Gateway | `IKeptTokenPolicyGateway` | what the instance allows its tokens |
| Reads | Clock | `TimeProvider` | the day of the creation |
| State change | Aggregate | `PersonalToken` (new), `IPersonalTokenRepository.Add` | `TokenKey` (identifier, fingerprint), `TokenGrant` (person, name, space, `TokenAbility`, `TokenValidity`) |
| State change | Gateway | `IPersonReadingsGateway.Keep` (new) | the reading of the person, unless a more recent one is kept |
| Refusal | Exception | `WebSignInRequired` (403, new) | the caller is a token, an agent, or an identity that does not come from the web page, or does not name its provider |
| Refusal | Exception | `NotAnInternalUser` (403) | a person of a partner company |
| Refusal | Exception | `NotATeamSpaceMember` (403) | the person has no role in the space |
| Refusal | Exception | `TokenNameUnreadable`, `TokenPermissionUnreadable`, `TokenDurationRefused` (422, new) | the name has no letter or digit, is over 100 characters or holds an invisible one; the permission is none of the four; the days are missing, or out of 1 to the longest the instance allows, 30 for Administration |
| Refusal | Exception | `PersonalTokensClosed` (403), `TokenPermissionNotAllowed` (422) | an administrator closed the personal tokens, or does not allow this permission |
| Refusal | Exception | `SpaceAdministrationMissing` (403) | Administration, asked by someone who does not administer the space |
| Refusal | Exception | `PersonalTokensUnreadable` (503, new) | the storage cannot be read or written, or holds a damaged token that hides those of the person: nothing is written |

Rules:

- **The token is random and shown once.** `foundry_pat_`, which secret scanners recognise, then 32 bytes of the cryptographic
  generator in 64 hexadecimal digits. The answer is the only place it appears, with `Cache-Control: no-store`: no log, trace,
  journal, error, address or storage of the browser holds it.
- **The fingerprint is a SHA-256, without salt.** A salt and a slow hash protect a password somebody chose, which can be guessed.
  256 random bits cannot: the fingerprint tells nothing of the token, and it allows a direct search. Foundry searches the
  fingerprint, never the token, so the time of the answer tells nothing useful either.
- **Four permissions, each including the ones before**: Reading, Generation, Proposal, Administration.
- **Administration is discouraged, and never there by default.** An administrator of the instance has to allow it first; only who administers
  the space gives it, for 30 days at most. The page offers 7 days and says why it is discouraged before the token is created: whoever holds
  it administers the space in the name of its person, and what it changes stays once it is over.
- **It always expires**, at the end of its last day in UTC: created on 2027-01-12 for 30 days, it serves until 2027-02-11 at
  23:59:59 UTC.
- **90 days at most.** The screen offers no more and the command refuses more. A token kept with a longer duration ends 90 days after its
  creation, wherever its last day counts: its calls, the lists, and the 90 days it then stays listed. The storage is not rewritten.
- **A token creates no token**, lists none and revokes none.
- **Nothing is written that the person would not see**: a token is added only once those of the person read, and in files only when the whole journal reads.

## Recognise the bearer of a token

Trigger: any call whose `Authorization` header holds a `foundry_pat_` token.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `IdentifyTokenBearer` (new) | `TokenFingerprint` |
| Reads | Repository, Gateways, Clock | `IPersonalTokenRepository.Find`, `IPersonReadingsGateway.Find`, `IKeptTokenPolicyGateway`, `TimeProvider` | the token, the last reading of its person, what the instance allows, now |
| Outcome | Read Model | `TokenBearer` (new) | the person as last read, and the `TokenScope` that limits them: one space, one permission, never above the strongest the instance allows |
| Refusal | Exception | `PersonalTokenRefused` (401, new) | Foundry does not know the token, it is badly written, a browser sent it, or its person has no role left in the space: one same answer |
| Refusal | Exception | `PersonalTokenRevoked` (401) | somebody revoked it, whether its last day is over or not: only who holds the real token reads it |
| Refusal | Exception | `PersonalTokenExpired` (401, new) | its last day is over: only who holds the real token reads it |
| Refusal | Exception | `PersonalTokensClosed` (403) | an administrator closed the personal tokens: only who holds a real token reads it |
| Refusal | Exception | `PersonalTokenAsleep` (401) | its person has not signed in for more than 30 days: only who holds the real token reads it |
| Refusal | Exception | `TooManyTokenCalls` (429, `Retry-After`) | the token made 600 calls in this minute |
| Refusal | Exception | `PersonalTokensUnreadable` (503) | the storage cannot be read: no token is accepted |

A refused token is never read as another identity, nor as no one. When several refusals hold, the first of this order is told: too many
calls, revoked, expired, closed, asleep.

## A token sleeps without its person

A token relies on what the provider last said of its person. Past 30 days it relies on it no more, and wakes as soon as a more recent
reading is kept: nothing is written when it falls asleep or wakes.

- **The days are those of UTC**: signed in on 2027-01-12, at any time, the tokens of the person serve until 2027-02-11 at 23:59:59 UTC
  (day 30) and are refused from 2027-02-12 (day 31).
- **Signed in means confirmed by the provider**: a sign-in to the web page, or the renewal of its session, which the provider may refuse.
  With the sign-in of GitHub, it is each time Foundry reads the person again there. Opening a page with a session not renewed changes nothing.
- **No token keeps itself awake**: a call made with a personal token, or by an agent, is no reading of the person.
- **Without the server-side session, every token the person sends to Foundry from a page whose client the instance names (`FOUNDRY_OIDC_PERSON_CLIENTS`) counts**, at
  the date it was issued. The token of any other client, a script's among them, keeps no personal token awake.
- **A reading that is missing or damaged wakes nothing**: the token is refused (`PersonalTokenRefused`, or 503 when it is damaged). The lists do
  not say that it sleeps, since Foundry does not know it.
- **The date is in the storage**, so every replica gives the same answer. A sleeping token can still be revoked.

## Limit or close the tokens of the instance

Trigger: `PATCH /api/admin/personal-token-policy`, from the Administration, « Personal tokens », body with one or more of
`{ "open": false, "longestDays": 30, "strongestPermission": "generation" }`. `GET` reads the policy and its journal.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DecideTokenPolicy` | `RoleDecisionId`, what was typed: open, longest days, strongest permission, each left out when it does not change; the versions of the policy it was decided on, when `If-Match` names them |
| Reads | Ports | `IUserAuthorization.RequireAdministrator`, `IPersonSignedIn` | an administrator of the instance, signed in to the web page |
| State change | Gateway | `ITokenPolicyJournalGateway.Record`, rule `TokenPolicies.Decide` | `TokenPolicyDecision`: the whole policy it leaves, the name of the administrator and when |
| Outcome | Read Model | `TokenPolicyJournalViewModel` (`ReadTokenPolicy`) | the policy, and the decisions, the most recent first |
| Refusal | Exception | `NotAnAdministrator`, `WebSignInRequired` (403) | anyone else, an agent included; an identity that does not come from the web page |
| Refusal | Exception | `TokenDurationRefused`, `TokenPermissionUnreadable` (422) | the days are out of 1 to 90; the permission is none of the four |
| Refusal | Exception | `SettingChanged` (412) | the policy changed since the versions named: nothing is decided |
| Refusal | Exception | `PersonalTokensUnreadable` (503) | the decisions cannot be read: no token is accepted either |
| Refusal | Exception | `TokenPolicyNotKept` (503) | the decision cannot be written: nothing changed, and the tokens still serve as before |

| What is decided | Tokens already created | New tokens |
| --- | --- | --- |
| The longest duration | keep their last day | refused past it |
| The strongest permission | limited to it at their next call, and given back when it is allowed again | refused above it |
| Closed | refused at their next call, until opened again | none is created |

- **Until an administrator decides**: open, 90 days, every permission but Administration.
- **Withdrawing a permission withdraws those that include it**: without Generation there is no Proposal.
- **A decision carries only what changes**, applied to the policy as it stands: an administrator who shortens the tokens never opens
  again those another just closed. A decision that changes nothing is not recorded.
- **A decision may say what it was decided on.** `GET` and `PATCH` give the version of the policy in `ETag`, the number of decisions that led
  there (`SettingVersion`). A `PATCH` that names it in `If-Match` is refused once another decision was recorded, compared under the lock of
  the journal; without `If-Match`, it is made as before.
- **It counts at the next call, on every replica**: each call reads the policy, as it reads the token.
- **Closed, the lists and the revocation go on.** « My tokens » says that the administrator closed them.
- **A policy that cannot be read closes the tokens** (503): Foundry never falls back to the widest one.

## Limit the calls of a token

600 calls for each token in a minute of the clock, on each replica. The entry point (`TokenCallIntake`) counts the call
(`CountTokenCall`), recognises its bearer (`IdentifyTokenBearer`), then gives the call back when the token is not accepted
(`GiveBackTokenCall`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `CountTokenCall`, `GiveBackTokenCall` | `PassId`, `TokenCall`: fingerprint and instant |
| State change | Gateway | `ITokenCallsGateway`, in memory | the calls of the token in the minute; the rule is `TokenCalls.WithOneMoreAt` |
| Refusal | Exception | `TooManyTokenCalls` (429, `Retry-After`) | the minute is full: the storage is not read |

- **Counted before the storage is read.** An accepted token costs at most 600 readings a minute, whether its calls come at once, insist
  past the limit, or leave before the answer: a reading once begun goes to its end.
- **A token that is not accepted has made no call**: invented, revoked, expired, closed, asleep, or not readable (503). It takes nothing from the
  budget of another, and is held in memory only while it is read. So each of its calls reads the storage, 600 at once at most: that is not
  limited by the minute.
- **A call the token may not make counts** (403): its token was accepted.
- **The answer is 429, with the seconds left in the minute in `Retry-After`.** It is no use: the last use does not change.
- **A clock that steps back gives no call back.** By an instant, the minute already begun goes on; by more, the calls made count in the
  minute the clock now says.
- **Each replica counts alone, in memory**: with three replicas a token makes up to 1,800 calls a minute, and a restart starts from zero.

## What a token gives

The rights are computed in one place, `UserRights.Within(TokenScope)`, from the roles of the person at the time of the call: the one
space of the token, the role of the person there and never more than Contributor, Reader with a Reading token.
With Administration, it is their very role: the token administers the space while they do, at each call. A right to manage a single API
never passes to a token, and no token ever administers the instance, even for one of its administrators.

The entry point then asks `IUserAuthorization.RequireTokenPermission` before every route, with the permission `PersonalTokenRoutes`
gives it. A route that is not in this table is closed. The use cases that open a pull request or decide on a proposal ask it again
(`RequireReviewer`, which refuses an agent too), and so does every change (`RequireChange`).

| Routes | Token needed |
| --- | --- |
| Catalogue, statuses of the contracts, operations, changes, languages of the typed clients, contract for a client or an SDK, recette address | Reading |
| A proposal: its content, archive, description, preview, checks, automatic merge | Reading |
| Divergences, preview of a correction, workflows built from the traffic | Reading |
| Generation from files, scenarios, a repository or Microcks; examples of an Arazzo; candidates of the traffic; import of a HAR file | Generation |
| Decisions on the examples, approval, taking back of a proposal, description of the pull request, opening and closing of a pull request (proposal or correction) | Proposal |
| Roles of the space, rights on its APIs, reading of their visibility, their calendar and end of service | Administration |
| Routes open without identity (probes, sign-in) | none: the token is not read there |
| Administration of the instance, repositories, requests to join, trusted pipelines, choice of the visibility and of the recette address of an API, partner openings, masks and portal, settings, team folder, memory, other screens of the web page, « My tokens », pages and routes for agents | none: `PersonalTokenNotAccepted` (403, new) |

`TokenMayNotGenerate`, `TokenMayNotPropose` and `TokenMayNotAdminister` (403) name the missing permission. What gives an access to others than
the people of the company, or to programs, is left to a person on the web page, whatever the permission: partner companies, pipelines, tokens,
agents. So is the visibility, since an API private no more is read again by the partner companies it was open to, and the recette address, where
people send their own secrets. The journals name the person of the token, not the token. API Foundry MCP takes the tokens of its own
sign-in, not these. The receiver of the traffic has its own tokens: a personal token does nothing there.

The catalogue still shows a token the APIs of other teams that every person of the company sees; `foundry apis --mine` lists those of
its space alone, and a private API of another space is never shown.

## Read one's tokens

Trigger: `GET /api/my-tokens`, page « My tokens », for everybody.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListPersonalTokens` (new) | — |
| Reads | Gateway | `ITokenUsesGateway.LastOf` | the last use kept of each token |
| Outcome | Read Model | `PersonalTokensViewModel` | `Tokens` (`Id`, `Name`, `Space`, `Permission`, `ExpiresOn`, `Expired`, `Asleep`, `LastUsedAt`, `LastUseUnknown`, `Revoked`: by whom and when), the most recent first; `GroupsReadAt`; `Policy`: open, longest days, permissions allowed |
| Refusal | Exception | `WebSignInRequired`, `NotAnInternalUser`, `PersonalTokensUnreadable` | as above |

**A token that ended, revoked or expired, stays listed for 90 days**, on this page and in the lists of the administrators: long enough to
understand what stopped a script. Then no list tells it any more; the storage keeps it, with who revoked it.

## Revoke a token

Trigger: `DELETE /api/personal-tokens/{id}`, or `DELETE /api/my-tokens/{id}`, the address the token was created at, from « My tokens », « Rights » or the Administration, once confirmed.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `RevokePersonalToken` | `PersonalTokenId` |
| Reads | Port | `IPersonSignedIn` | who revokes, signed in to the web page |
| Reads | Repository | `IPersonalTokenRepository.Find` | the token |
| Reads | Port | `IUserAuthorization` | whether the caller manages the members of its space |
| State change | Aggregate | `PersonalToken.Revoked`, `IPersonalTokenRepository.Save` | `TokenRevocation`: the name of the caller and when |
| Refusal | Exception | `PersonalTokenNotFound` (404) | nobody created it, or the caller may not revoke it: one same answer |
| Refusal | Exception | `WebSignInRequired`, `NotAnInternalUser` (403), `PersonalTokensUnreadable` (503) | as above |

Rules:

- **Three people may**: the person of the token, whatever became of their roles, an administrator of its space, an administrator of the
  instance. Anyone else reads that no such token exists, even with its identifier.
- **It counts at the next call, on every replica**: each call reads the storage, and no replica remembers a token. The check comes first in
  a call, so a call already accepted goes to its end, whatever it opens.
- **It cannot be undone**, and the first one stays: revoked twice, or by two people at once, the token keeps one name and one date.
- **The window names the token and its space**, and its last day when the same person gave the same name to two tokens of that space.
- **A token that serves no more is left as it is**: revoking one that expired answers the same and writes nothing.

## Keep the last use

Trigger: the answer of a call made with a token (`RecordTokenUse`), once it is sent.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `RecordTokenUse` | `PassId`, `TokenUse`: fingerprint and instant |
| State change | Gateway | `ITokenUsesGateway.Keep` | the use, unless one of less than an hour before is kept |

- **Once an hour for each token, all replicas together**: the storage decides, so the date told is at most an hour late. The page says so.
- **A call never waits for it nor fails with it.** The uses noted wait in a bounded line that one worker of the instance writes, 5 seconds at
  most each, up to 30 when another writer holds the SQLite database; past 1,024 the oldest are dropped. A failure is logged once, and the next use tries again. What waits is written before the
  instance stops; a crash loses it.
- **A refused call (401, 403, or any 429) is no use**: the date tells when the token last opened something.
- **No use recorded** says just that: the token never served, or its use could not be kept.
- **A last use that cannot be read is unknown**, and the page says so in words. It closes no list and stops no revocation, whether one use
  is damaged or their whole storage is out of reach: the log says it once, on each replica, and the next use takes the place of a damaged one.

## Read the tokens of a space, or of the instance

Trigger: `GET /api/admin/team-spaces/{space}/personal-tokens` (« Rights »), `GET /api/admin/personal-tokens` (Administration, « Personal
tokens »).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListSpaceTokens`, `ListInstanceTokens` | the space; — |
| Reads | Ports | `IUserAuthorization`, `IPersonSignedIn` | the caller manages the members of the space, or administers the instance, and is signed in to the web page |
| Reads | Port | `IIssuedTokenSources`, over `IPersonalTokenRepository.All`, `ITokenUsesGateway.LastOf`, `IPersonReadingsGateway.Find` | the tokens, their last use, the name of each person |
| Outcome | Read Model | `IssuedTokensViewModel` | each token as its person reads it, and `Person`: their name when last read, else their identifier at the provider |
| Refusal | Exception | `MembersManagementMissing`, `NotATeamSpaceMember`, `NotAnAdministrator` (403), `PersonalTokensUnreadable` (503) | an agent is none of these, whoever connected it; the last one as soon as one token cannot be read: a list that hides one would mislead |
| Refusal | Exception | `SpaceUnknown` (404) | an administrator of the instance names a team space Foundry does not know |
| Refusal | Exception | `WebSignInRequired` (403) | the caller is an identity that does not come from the web page |

The administrator of a space reads the tokens of that space alone, not those the same people have elsewhere.

## Keep what the provider last said of the person

Trigger: a request of the web page after a sign-in, a renewal of the session, or a new token of the page (`RefreshPersonReading`).

The groups of a person are known only when they sign in, so their tokens rely on the last ones read, with their date.

- **A role decided in Foundry counts at the next call**: given to a name or to a group, it is read each time.
- **A group left at the provider counts at the next sign-in** of the person. Until then the tokens keep the groups of the date « My
  tokens » shows. Somebody removed from the provider never signs in again: their tokens sleep after 30 days. An
  administrator stops them sooner by revoking them, or by withdrawing the role of the person, or of the group.
- **The most recent reading wins**, whatever the order the replicas write them in. It is kept only for a person who has a token: a
  reading made before their first token is kept when that session next opens the page, and then wins over the older one the token was
  created with.
- **Without the server-side session, every token the person sends to Foundry from a page whose client the instance names (`FOUNDRY_OIDC_PERSON_CLIENTS`) is a reading**, and no other. One
  without the `groups` claim leaves their personal tokens only the roles given to their address, until the page is opened again.
- **The person is their issuer and identifier**, never their name: a renamed person keeps their tokens. Under another issuer or
  identifier it is another person, who does not see the former tokens; an administrator does. With the sign-in of GitHub, which names no issuer, the address
  of that GitHub's API takes its place: the same number at github.com and at a GitHub Enterprise Server is two people. An identity
  that names neither creates no token, and a token kept without issuer does not read.
- **A reading that cannot be kept stops no page**: the log says it, and the next request tries again.
- **A damaged reading gives no group**: the tokens of the person are refused (503) until a reading replaces it, when they open the page
  again or at the latest when their session is renewed.

## Storage

| Storage | Tokens and revocations | Last uses | Last readings |
| --- | --- | --- | --- |
| Files | `.access/personal-tokens.jsonl`, appended | `.access/personal-token-uses/<fingerprint>`, replaced | `.access/personal-token-people/<key>.json`, replaced |
| SQLite, PostgreSQL | table `personal_tokens`, column `revocation` | column `used_at` | table `personal_token_people` |

In files, a line of the tokens that cannot be read closes them all, since Foundry could not tell whose it is: no token is accepted nor
created until an operator repairs it. In a database, whose columns say whose a row is, a damaged row closes itself, and the list and
the creation of its person, and the lists of the administrators; the other tokens go on. The log says once, on each replica, which line, row or person it is.

The decisions on the policy are appended to `.access/personal-token-policy.jsonl`, or to the table `personal_token_policy_decisions`. The
last one holds, and each call reads them all, since any damaged decision closes every token, in files and in a database, until an operator repairs it: the Administration cannot.

A revocation that is damaged, or empty, never counts as none: the token is refused.

In files, each call reads the whole journal, once and in proportion to its lines: 40,000 tokens, all revoked, take less than a
second. Nothing bounds how many tokens a person creates, and no line is ever removed: an instance with many tokens keeps them in a database,
which reads one row of them.

## Traceability

The sleep is no requirement of the PRD: it completes the bounds of A6.2.

| Criterion | PRD | Story |
| --- | --- | --- |
| The token is shown once, then its name, space, permission and last day | A6.1, A6.3 | #923 AC-01 |
| The CLI lists the APIs of the space of the token alone | A6.1 | #923 AC-02 |
| A Reading token does not propose, and no pull request is opened | A6.1 | #923 AC-03 |
| A role withdrawn stops the token at the next call | A6.1 | #923 AC-04 |
| An expired token is refused and says so | A6.1 | #923 AC-05 |
| A Generation token generates and does not propose | A6.1 | #923 example 6 |
| The person reads the last use of each token | A6.4 | #924 AC-01 |
| A revoked token is refused at the next call | A6.4 | #924 AC-02 |
| The administrator of a space sees and revokes its tokens alone | A6.4 | #924 AC-03 |
| The administrator of the instance revokes any, and the person reads by whom | A6.4 | #924 AC-04 |
| A token lasts 90 days at most, an older one too | A6.2 | #929 AC-01 |
| A token sleeps after 30 days without sign-in | A6.2 | #929 AC-02 |
| The next sign-in wakes it | A6.2 | #929 AC-03 |
| A token makes 600 calls a minute at most | NFR-A04 | #929 AC-04 |
| The administrator shortens the new tokens, and those created keep their last day | A6.2 | #925 AC-01 |
| A permission withdrawn stops the tokens already created | A6.2 | #925 AC-02 |
| The administrator closes the tokens, then opens them again | A6.2 | #925 AC-03 |
| Nobody is offered Administration until the instance allows it | A6.1, A6.2 | #1108 AC-01 |
| The page says why Administration is discouraged before the token is created | A6.1 | #1108 AC-02 |
| An Administration token administers its space alone, while its person does | A6.1 | #1108 AC-03 |
| No token creates, lists or revokes a token | A6.1 | #1108 AC-04 |
| An Administration token lasts 7 days by default, 30 at most | A6.1 | #1108 AC-05 |

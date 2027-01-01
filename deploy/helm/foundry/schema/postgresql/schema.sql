-- The state Foundry produces, kept in PostgreSQL when the instance's storage mode is postgresql (PRD of the portal §12),
-- shared by every replica. The desired state, declarative: Atlas compares it with the database and applies the
-- difference (the chart's schema Job, before Foundry starts). Foundry never applies it: it reads the version below at
-- start and refuses to start on another one. What a person writes and Microcks reads (contracts, examples, generation
-- rules, pages, team settings) stays in git and never has a table here.

-- The version of this schema, one per dialect: the default of its only column, so that the schema alone carries it, no
-- row needed. Raise it with every change of this file, together with the version Foundry expects.
CREATE TABLE foundry_schema (
  version bigint NOT NULL DEFAULT 48
);

-- One proposal per row (EP-008-S06): the JSON document the file mode writes, as text (jsonb would rewrite it), and the
-- time it was first submitted (in .NET ticks, UTC), which retention compares.
CREATE TABLE proposals (
  team_space text NOT NULL,
  id text NOT NULL,
  submitted_at bigint NOT NULL,
  document text NOT NULL,
  PRIMARY KEY (team_space, id)
);

CREATE INDEX proposals_submission ON proposals (team_space, submitted_at);

-- One contract proposed from the traffic per row (FR-107): structure only, never a value of the traffic (NFR-02), the
-- JSON document the file mode writes, as text. Never forgotten.
CREATE TABLE proposed_contracts (
  team_space text NOT NULL,
  id text NOT NULL,
  document text NOT NULL,
  PRIMARY KEY (team_space, id)
);

-- The decision journal (E1.13): one decision per row, appended in position order, never rewritten.
CREATE TABLE decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  team_space text NOT NULL,
  proposal_id text NOT NULL,
  operation text NOT NULL,
  item_name text NOT NULL,
  decision text NOT NULL,
  reason text NOT NULL,
  reviewer text NOT NULL,
  decided_at text NOT NULL
);

CREATE INDEX decisions_journal ON decisions (team_space, position);

-- The contract changes journal (E1.13): one pull request per row, the JSON line the file mode appends, as text, in position
-- order, never rewritten.
CREATE TABLE contract_changes (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  team_space text NOT NULL,
  line text NOT NULL
);

CREATE INDEX contract_changes_journal ON contract_changes (team_space, position);

-- The delivered examples journal (FR-104): an opening or a settlement of a pull request per row, the JSON line the file
-- mode appends, never a value of an example (NFR-02). A settlement names its pull request: at most one per pull request,
-- whichever replica settles it first (an opening names none, and NULLs never collide).
CREATE TABLE delivered_examples (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  team_space text NOT NULL,
  settled_address text NULL,
  line text NOT NULL
);

CREATE INDEX delivered_examples_journal ON delivered_examples (team_space, position);

CREATE UNIQUE INDEX delivered_examples_settlement ON delivered_examples (team_space, settled_address);

-- The last reading of Microcks of each team space (FR-104, NFR-03): the JSON document the file mode writes, replaced.
CREATE TABLE microcks_readings (
  team_space text NOT NULL PRIMARY KEY,
  document text NOT NULL
);

-- The path decisions journal (E2.12): one decision per row, the JSON line the file mode appends, in position order,
-- never rewritten.
CREATE TABLE path_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  team_space text NOT NULL,
  line text NOT NULL
);

CREATE INDEX path_decisions_journal ON path_decisions (team_space, position);

-- The last audit of each contract of a team space and the repository its git audits were read from (E1.9): the JSON
-- document the file mode writes, replaced under the lock of the team space's audits.
CREATE TABLE contract_audits (
  team_space text NOT NULL PRIMARY KEY,
  document text NOT NULL
);

-- The internal view of the catalogue (FR-101): one row, the JSON document the file mode writes, as text, replaced by each
-- pass of the projection; its generation rises with each pass, so that every replica keeps the document it read until it
-- changes.
CREATE TABLE catalogue (
  id integer PRIMARY KEY CHECK (id = 1),
  generation bigint NOT NULL,
  document text NOT NULL
);

-- The passes of the projection of the instance (FR-101, #618 Q1): one row, the interval the last pass claimed, counted
-- from the epoch in intervals of the projection, so that the replicas run one pass per interval between them; a second
-- row does the same for the pass that writes and proposes the mocks of the partners (FR-604).
CREATE TABLE catalogue_passes (
  id integer PRIMARY KEY CHECK (id IN (1, 2)),
  slot bigint NOT NULL
);

-- The operations of each API of the catalogue (FR-103): one row per API name, the version described and the JSON
-- document the file mode writes, the text of its contract (FR-604), read by the mocks of the partners alone, and what
-- changes with either of the two, replaced by each pass.
CREATE TABLE api_operations (
  api text PRIMARY KEY,
  version text NOT NULL,
  document text NOT NULL,
  contract text,
  revision text NOT NULL DEFAULT ''
);

-- The traffic counts of each replica and start, per team space (FR-102, FR-103): names and numbers only, never a value
-- of the traffic (NFR-02), the JSON document the file mode writes; deleted once nothing of them is kept. Each replica
-- writes its own rows.
CREATE TABLE replica_traffic_counts (
  team_space text NOT NULL,
  replica text NOT NULL,
  document text NOT NULL,
  PRIMARY KEY (team_space, replica)
);

-- The sum of the counts of every replica, one row per team space (FR-102, FR-103), replaced by each pass.
CREATE TABLE summed_traffic_counts (
  team_space text PRIMARY KEY,
  document text NOT NULL
);

-- The divergence decisions journal (E2.10): one decision per row, appended in position order under the lock of the
-- team space's decisions, never rewritten; the path of the field as a JSON array of names.
CREATE TABLE divergence_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  team_space text NOT NULL,
  api text NOT NULL,
  version text NOT NULL,
  operation text NOT NULL,
  part text NOT NULL,
  location text NOT NULL,
  field text NOT NULL,
  rule text NOT NULL,
  choice text NOT NULL,
  decider text NOT NULL,
  decided_at text NOT NULL
);

CREATE INDEX divergence_decisions_journal ON divergence_decisions (team_space, position);

-- The memory of each team space (E4.2, PRD H1): a confirmation or a discard for good per row, the JSON line the file mode
-- appends, never rewritten. The room of the discards is measured and the row added under the lock of the team space.
CREATE TABLE team_memory (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  team_space text NOT NULL,
  discarded boolean NOT NULL,
  line text NOT NULL
);

CREATE INDEX team_memory_journal ON team_memory (team_space, discarded, position);

-- The audit of first launches (E5.6, §11 Audit): who set a team space up, when and with which choices, the JSON line
-- the file mode appends, never rewritten.
CREATE TABLE team_setups (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  team_space text NOT NULL,
  line text NOT NULL
);

CREATE INDEX team_setups_journal ON team_setups (team_space, position);

-- The journal of the AI calls of each team space (§11 Audit): one call per row, the JSON line the file mode appends,
-- the time it was kept in UTC ticks. Bounded by slices: once a slice is full, the next call starts another one and the
-- slice before the full one is deleted.
CREATE TABLE ai_calls (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  team_space text NOT NULL,
  slice bigint NOT NULL,
  kept_at bigint NOT NULL,
  line text NOT NULL
);

CREATE INDEX ai_calls_journal ON ai_calls (team_space, slice, position);

-- The AI outputs of each team space, provider and API version (E1.7): the JSON document the file mode writes, replaced.
CREATE TABLE ai_outputs (
  team_space text NOT NULL,
  provider text NOT NULL,
  api text NOT NULL,
  version text NOT NULL,
  document text NOT NULL,
  PRIMARY KEY (team_space, provider, api, version)
);

-- The notices to the consumers of each team space (FR-303): one notice of a proposed version per row, the JSON line the
-- file mode appends (names and a date only), never rewritten.
CREATE TABLE consumer_notices (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  team_space text NOT NULL,
  line text NOT NULL
);

CREATE INDEX consumer_notices_journal ON consumer_notices (team_space, position);

-- The reviews of the migration guides of the breaking changes (FR-304): one review per guide of an API, the JSON line the
-- file mode appends (the owner team, the date and, once accepted, the guide published), never rewritten; the key refuses
-- a second review of one guide.
CREATE TABLE migration_guide_reviews (
  api text NOT NULL,
  guide text NOT NULL,
  line text NOT NULL,
  PRIMARY KEY (api, guide)
);

-- The dates until which the versions of an API stay served, as its owner team announced them (FR-305): one announcement
-- per row, the JSON line the file mode appends (the version, the date and the one it replaces, the owner team, the instant),
-- never rewritten; the identifier of the announcement refuses it twice.
CREATE TABLE service_end_announcements (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  api text NOT NULL,
  line text NOT NULL
);

CREATE INDEX service_end_announcements_journal ON service_end_announcements (api, position);

-- The journal of the visibility of the APIs (A5.2): one row per decision of the owner team (public, internal, private), in
-- the order they were recorded, holding the very JSON line the file mode appends; a decision is kept once, never rewritten.
CREATE TABLE api_visibility_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  api text NOT NULL,
  line text NOT NULL
);

CREATE INDEX api_visibility_decisions_journal ON api_visibility_decisions (api, position);

-- The journal of the recette addresses of the APIs (FR-502): one row per decision of the owner team (declared, changed,
-- withdrawn), in the order they were recorded, holding the very JSON line the file mode appends; a decision is kept once,
-- never rewritten.
CREATE TABLE api_recette_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  api text NOT NULL,
  line text NOT NULL
);

CREATE INDEX api_recette_decisions_journal ON api_recette_decisions (api, position);

-- The « public » view of the catalogue (A5.2): the APIs whose visibility is public, as anyone reads them without signing in;
-- one row, the JSON document the file mode writes, replaced whole by each projection.
CREATE TABLE public_catalogue (
  id integer NOT NULL PRIMARY KEY CHECK (id = 1),
  document text NOT NULL
);

-- The decisions of the owner teams opening their APIs to named partner companies, or closing them again (FR-601): one
-- decision per row, the JSON line the file mode appends (the API, the company, opening, closing or dismissal of an opening an
-- import proposed, who and when), never
-- rewritten; the identifier of the decision refuses it twice.
CREATE TABLE partner_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  api text NOT NULL,
  line text NOT NULL
);

-- The view of the catalogue of each partner company (FR-601): one row per company, the JSON document the file mode writes
-- (the APIs open to it, their version and the date of the pass that verified them), replaced by each pass.
CREATE TABLE partner_catalogues (
  company text NOT NULL PRIMARY KEY,
  document text NOT NULL
);

-- The keys that protect the browser session (its cookie and the sign-in it starts), shared by every replica: one key per
-- row, the XML of ASP.NET Core's key ring under its name, kept once, never rewritten.
CREATE TABLE browser_session_keys (
  name text NOT NULL PRIMARY KEY,
  xml text NOT NULL
);

-- The sessions of the browser, shared by every replica: the session cookie names one row, which holds its ticket as the
-- key ring protects it (the person, the tokens of the provider) and the instant it ends, in milliseconds since 1970.
CREATE TABLE browser_sessions (
  id text NOT NULL PRIMARY KEY,
  ticket bytea NOT NULL,
  expires_at bigint NOT NULL
);

-- The repositories the administrators gave to Foundry to hold the SDK of an API in a language (EP-007): one per row, in the
-- order they were given, the JSON line the file mode appends (the identifier, the API, the language, the forge and the
-- repository), never rewritten; one repository per API and language, and one API and language per repository.
CREATE TABLE sdk_repositories (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  api text NOT NULL,
  language text NOT NULL,
  forge text NOT NULL,
  repository text NOT NULL,
  line text NOT NULL,
  UNIQUE (api, language),
  UNIQUE (forge, repository)
);

-- The contracts Foundry imported for the SDK repositories (EP-007): one per row, in the order it saw them in force, the JSON
-- line the file mode appends (the identifier, the API, the language, the version, the repository, the path and the commit of
-- the contract, the identifier the forge gives the SDK repository, and when), never rewritten.
CREATE TABLE sdk_contracts (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  api text NOT NULL,
  language text NOT NULL,
  line text NOT NULL
);

-- The decisions about the partner companies (FR-603): one per row, a declaration, a change or a withdrawal, in the order
-- they were made, the JSON line the file mode appends (the identifier, the company, its issuer and its administrator, who
-- decided and when), never rewritten; the companies are what the rows make of them, read under the lock of the journal.
CREATE TABLE partner_companies (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The automatic merge of a proposal by the team's rule (E4.3): one per row, the JSON document the file mode writes, and its
-- state, which the retries select by; forgotten with its proposal.
CREATE TABLE automatic_merges (
  team_space text NOT NULL,
  proposal_id text NOT NULL,
  state text NOT NULL,
  document text NOT NULL,
  PRIMARY KEY (team_space, proposal_id)
);

-- The pull requests each team space opened (#1207): one per row, by the identifier its opening gave, the JSON document the
-- file mode writes, so that the team space alone closes it.
CREATE TABLE opened_pull_requests (
  team_space text NOT NULL,
  id text NOT NULL,
  document text NOT NULL,
  PRIMARY KEY (team_space, id)
);

-- The decisions of the administrators on the roles of the team spaces (A2.2): one per row, in the order they were recorded,
-- the JSON line the file mode appends (the identifier, the team space, the group, the role replaced and the new one, who
-- decided it and when), never rewritten.
CREATE TABLE space_role_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  space text NOT NULL,
  line text NOT NULL
);

CREATE INDEX space_role_decisions_journal ON space_role_decisions (space, position);

-- The decisions of the administrators on the rights on single APIs (A2.2): one per row, in the order they were recorded, the
-- JSON line the file mode appends (the identifier, the team space, the group or the person, the API, the right replaced and
-- the new one, who decided it and when), never rewritten.
CREATE TABLE api_right_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  space text NOT NULL,
  line text NOT NULL
);

CREATE INDEX api_right_decisions_journal ON api_right_decisions (space, position);

-- The decisions of the administrators on the repositories of the team spaces (A2.8): one per row, in the order they were recorded,
-- the JSON line the file mode appends (the identifier of the decision, attached or detached, the team space, the forge, the
-- repository, who decided it and when), never rewritten.
CREATE TABLE team_repository_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The decisions of the administrators on the assignment of the APIs to the team spaces (A4.1): one per row, in the order they were
-- recorded, the JSON line the file mode appends (the identifier of the decision, assigned or withdrawn, the API, the team space, who
-- decided it and when), never rewritten.
CREATE TABLE api_assignment_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The decisions of the administrators on the team spaces (A2.2): one per row, in the order they were recorded, the JSON line the
-- file mode appends (the identifier of the decision, created or renamed, the team space, its name from then on, who decided it
-- and when), never rewritten.
CREATE TABLE team_space_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The mocks of the partner companies (FR-604): one row per company, the JSON document the file mode writes (the texts of the
-- contract and of the examples of each API open to it, without what is masked), replaced whole by each pass that changes it.
CREATE TABLE partner_mocks (
  company text NOT NULL PRIMARY KEY,
  document text NOT NULL
);

-- The declarations of the sandbox repository by the administrators (FR-604): one per row, in the order they were recorded, the
-- JSON line the file mode appends (the identifier, the forge, the repository, who declared it and when), never rewritten.
CREATE TABLE sandbox_repositories (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The personal tokens of the people (A6.1, A6.3): one per row, in the order they were created, found by the SHA-256 of the token, which
-- is kept nowhere; the person, as the SHA-256 of their identifier at the provider, and the JSON line the file mode appends (the
-- identifier, the name, the team space, the permission, the creation and the last day), never rewritten. Beside it, the JSON line
-- of its revocation (the token, who revoked it and when), written once, and the instant of its last use in milliseconds since 1970,
-- written at most once an hour (A6.4).
CREATE TABLE personal_tokens (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  fingerprint text NOT NULL UNIQUE,
  person text NOT NULL,
  line text NOT NULL,
  revocation text,
  used_at bigint
);

CREATE INDEX personal_tokens_person ON personal_tokens (person, position);

-- What the identity provider last said of the people who created a personal token (A6.1): one row per person, the instant of the reading
-- in milliseconds since 1970, and the JSON document the file mode writes (the name, the groups, the verified address), replaced by a
-- more recent reading only.
CREATE TABLE personal_token_people (
  person text NOT NULL PRIMARY KEY,
  read_at bigint NOT NULL,
  document text NOT NULL
);

-- The requests of the people to join the team spaces (A2.10): one row per step, asked, withdrawn or refused, in the order they were
-- recorded, the JSON line the file mode appends (the identifier of the request, the step, the team space, the verified address of the
-- person, who did it and when), never rewritten. A request accepted is a row of space_role_decisions.
CREATE TABLE space_join_requests (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  line text NOT NULL
);

-- The decisions of the administrators on the organisations of Azure DevOps whose pipelines Foundry trusts (EP-007): one per row, in the
-- order they were recorded, the JSON line the file mode appends (the identifier of the decision, declared or withdrawn, the forge, the
-- identifier of the organisation and its name, who decided it and when), never rewritten.
CREATE TABLE trusted_forge_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The decisions on the pipelines trusted to read the contract of an API (EP-007): one per row, in the order they were recorded, the JSON line
-- the file mode appends (the identifier of the decision, authorised or revoked, the API, the forge and the repository, the identifiers of the
-- repository and of its account and the team space for an authorisation, who decided it and when), never rewritten.
CREATE TABLE trusted_pipeline_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The claims of the team spaces on the APIs without owner (A4.4): one row per step, claimed, withdrawn or refused, in the order they were
-- recorded, the JSON line the file mode appends (the identifier of the claim, the step, the API, the team space, how many decisions on the
-- assignments and on the repositories came before, the repositories the API was imported from then, who did it and when), never rewritten.
-- A claim validated is a row of api_assignment_decisions.
CREATE TABLE api_claims (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  line text NOT NULL
);

-- The decisions of the administrators on whether a person of another team may validate a claim on an API (A4.7): one per row, in the order
-- they were recorded, the JSON line the file mode appends (the identifier of the decision, whether it is active, who decided it and when),
-- never rewritten. The last one holds; active until one is taken.
CREATE TABLE other_team_validation_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The deletions of the APIs from the catalogue of Foundry (A2.9): one row per decision, deleted or restored, in the order they were
-- recorded, the JSON line the file mode appends (the identifier, the step, the API, who decided it and when), never rewritten. Nothing
-- else of the API is deleted: its team, its partners, its masks and its visibility stay in their own tables.
CREATE TABLE api_deletion_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The decisions of the administrators on what the instance allows its personal tokens (A6.2): one per row, in the order they were recorded,
-- the JSON line the file mode appends (the identifier of the decision, whether they are open, the days of the longest one, the strongest
-- permission, who decided it and when), never rewritten. The last one holds. All are read at each call made with a
-- personal token: one damaged row closes every token.
CREATE TABLE personal_token_policy_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The agents of the people (A6.5): one row per step, asked, connected, refused or disconnected, in the order they were recorded, the JSON line the file mode
-- appends (the identifier of the step, the issuer and the subject of the person, the client of the agent, who did it, when, and for a connection the
-- team space and the permission ticked), never rewritten. The last one of an agent holds. All are read at each call an agent makes: one
-- damaged row refuses every agent.
CREATE TABLE agent_steps (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  line text NOT NULL
);

-- The last activity of each agent (A6.10): one row per agent, the SHA-256 of its reference, which names neither its person nor its
-- client, and the instant in milliseconds since 1970, written at most once an hour. Losing a row changes no right.
CREATE TABLE agent_uses (
  fingerprint text NOT NULL PRIMARY KEY,
  used_at bigint
);

-- What the agents did (A6.11): one row per call of a connected agent, those refused too, the agent as agent_uses names it, its day in UTC (days since
-- 0001-01-01) and the JSON line the file mode appends (when, the operation, the names its path holds, the right used and what became of it), never what the
-- call or its answer held. At most 2000 rows a day for an agent, deleted after 90 days. Losing a row changes no right.
CREATE TABLE agent_calls (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  agent text NOT NULL,
  day bigint NOT NULL,
  line text NOT NULL
);

CREATE INDEX agent_calls_journal ON agent_calls (agent, day, position);

CREATE INDEX agent_calls_days ON agent_calls (day);

-- The last score of the contract of each API, for the agents and for the humans: one row per API, the JSON document the file mode writes
-- (the version scored, the print of its contract, the version of the grid, the date and the points of each criterion, and why they moved), replaced by each
-- new score. Never a text of the contract.
CREATE TABLE contract_scores (
  api text NOT NULL PRIMARY KEY,
  document text NOT NULL
);

-- What Foundry and Microcks add to each API, beside the score of its contract: one row per API, the JSON document the file mode writes
-- (its points on each need, and how they moved), replaced when a pass of the catalogue finds that one moved. Never an example nor a call.
CREATE TABLE api_contributions (
  api text NOT NULL PRIMARY KEY,
  document text NOT NULL
);

-- The guides the team that owns each API wrote beside its contract, in its repository: one row per API, the JSON document the file mode
-- writes (the text of each guide, the identity of its file in git, its last change, and what was left out), replaced when a pass of the
-- catalogue finds that a guide changed. A copy: the repository stays the source.
CREATE TABLE api_guides (
  api text NOT NULL PRIMARY KEY,
  document text NOT NULL
);

-- The card of the agent that serves each API, written by its team beside its contract, in its repository: one row per API, the JSON document
-- the file mode writes (the text of the last valid card, the identity of its file in git, its last change, and what to correct in the file
-- refused since), replaced when a pass of the catalogue finds that the card changed. A copy: the repository stays the source.
CREATE TABLE agent_cards (
  api text NOT NULL PRIMARY KEY,
  document text NOT NULL
);

-- The last contract of an API whose operations cannot be described (#1014): one row per API, its version and its text, for its score to
-- say that it cannot be read; removed as soon as a contract of this API is described.
CREATE TABLE undescribed_contracts (
  api text NOT NULL PRIMARY KEY,
  version text NOT NULL,
  contract text NOT NULL
);

-- The scoring of the last contract of each API (#1014): one row per API, the JSON document the file mode writes (the version and the
-- print of the contract, the grid, the state, how many attempts were made and when the next one may start), replaced as the scoring moves on.
CREATE TABLE scoring_tasks (
  api text NOT NULL PRIMARY KEY,
  document text NOT NULL
);

-- The archiving of the team spaces (A2.2): one row per decision, archived or restored, in the order they were recorded, the JSON line the
-- file mode appends (the identifier, the step, the space, who decided it and when), never rewritten. Nothing of the space is deleted: its
-- roles, its repositories, its journals and its proposals stay in their own tables.
CREATE TABLE space_archive_decisions (
  position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  id text NOT NULL UNIQUE,
  line text NOT NULL
);

-- The creations asked with an idempotency key (#1052), shared by every replica: one row per key, named by a print that tells neither the
-- person nor the key, the JSON document the file mode writes (the print of what was asked, where the call stands and its answer, never one
-- that held a secret) and the instant it is forgotten, in milliseconds since 1970.
CREATE TABLE repeatable_calls (
  id text NOT NULL PRIMARY KEY,
  document text NOT NULL,
  expires_at bigint NOT NULL
);

-- The evolutions of the contract of an API that the agents propose to its owner team (FR-204): one row per evolution, the JSON document the
-- file mode writes (who proposes it and when, why, each passage and what replaces it), under the team space that proposes it. Never forgotten.
CREATE TABLE contract_evolutions (
  api text NOT NULL,
  id text NOT NULL,
  team_space text NOT NULL,
  document text NOT NULL,
  PRIMARY KEY (api, id)
);

-- What Foundry read last in Microcks, so that the traffic is counted while it does not answer (FR-102): one row for the list of its APIs
-- (`apis`: what tells their owner and their labels) and one per contract, named by a print of its API, the JSON documents the file mode
-- writes. Replaced by the next reading; the contract of an API Microcks no longer holds is deleted.
CREATE TABLE microcks_last_reading (
  id text NOT NULL PRIMARY KEY,
  document text NOT NULL
);

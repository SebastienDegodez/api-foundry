-- The state Foundry produces, kept in PostgreSQL when the instance's storage mode is postgresql (PRD of the portal §12),
-- shared by every replica. The desired state, declarative: Atlas compares it with the database and applies the
-- difference (the chart's schema Job, before Foundry starts). Foundry never applies it: it reads the version below at
-- start and refuses to start on another one. What a person writes and Microcks reads (contracts, examples, generation
-- rules, pages, team settings) stays in git and never has a table here.

-- The version of this schema, one per dialect: the default of its only column, so that the schema alone carries it, no
-- row needed. Raise it with every change of this file, together with the version Foundry expects.
CREATE TABLE foundry_schema (
  version bigint NOT NULL DEFAULT 2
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

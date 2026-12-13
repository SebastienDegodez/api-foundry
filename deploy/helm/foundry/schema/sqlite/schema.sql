-- The state Foundry produces, kept in SQLite when the instance's storage mode is sqlite (PRD of the portal §12).
-- The desired state, declarative: Atlas compares it with the database and applies the difference (the chart's schema
-- Job, before Foundry starts). Foundry never applies it: it reads the version below at start and refuses to start on
-- another one. What a person writes and Microcks reads (contracts, examples, generation rules, pages, team settings)
-- stays in git and never has a table here.

-- The version of this schema: the default of its only column, so that the schema alone carries it, no row needed.
-- Raise it with every change of this file, together with the version Foundry expects.
CREATE TABLE foundry_schema (
  version INTEGER NOT NULL DEFAULT 2
);

-- One proposal of examples per row (EP-008-S06): the JSON document the file mode writes, first submission time in UTC
-- ticks for the retention (forgotten rows are deleted).
CREATE TABLE proposals (
  team_space TEXT NOT NULL,
  id TEXT NOT NULL,
  submitted_at INTEGER NOT NULL,
  document TEXT NOT NULL,
  PRIMARY KEY (team_space, id)
);

CREATE INDEX proposals_submission ON proposals (team_space, submitted_at);

-- One contract proposed from the traffic per row (FR-107): structure only, never a value of the traffic (NFR-02), the
-- JSON document the file mode writes. Never forgotten.
CREATE TABLE proposed_contracts (
  team_space TEXT NOT NULL,
  id TEXT NOT NULL,
  document TEXT NOT NULL,
  PRIMARY KEY (team_space, id)
);

-- The decision journal (E1.13): one decision per row, appended in position order, never rewritten.
CREATE TABLE decisions (
  position INTEGER NOT NULL PRIMARY KEY,
  team_space TEXT NOT NULL,
  proposal_id TEXT NOT NULL,
  operation TEXT NOT NULL,
  item_name TEXT NOT NULL,
  decision TEXT NOT NULL,
  reason TEXT NOT NULL,
  reviewer TEXT NOT NULL,
  decided_at TEXT NOT NULL
);

CREATE INDEX decisions_journal ON decisions (team_space, position);

-- The internal view of the catalogue (FR-101): one row, the JSON document the file mode writes, replaced by each pass of
-- the projection; its generation rises with each pass, so that a reading keeps the document it read until it changes.
CREATE TABLE catalogue (
  id INTEGER NOT NULL PRIMARY KEY CHECK (id = 1),
  generation INTEGER NOT NULL,
  document TEXT NOT NULL
);

-- The operations of each API of the catalogue (FR-103): one row per API name, the version described and the JSON
-- document the file mode writes, replaced by each pass.
CREATE TABLE api_operations (
  api TEXT NOT NULL PRIMARY KEY,
  version TEXT NOT NULL,
  document TEXT NOT NULL
);

-- The traffic counts of each replica and start, per team space (FR-102, FR-103): names and numbers only, never a value
-- of the traffic (NFR-02), the JSON document the file mode writes; deleted once nothing of them is kept.
CREATE TABLE replica_traffic_counts (
  team_space TEXT NOT NULL,
  replica TEXT NOT NULL,
  document TEXT NOT NULL,
  PRIMARY KEY (team_space, replica)
);

-- The sum of the counts of every replica, one row per team space (FR-102, FR-103), replaced by each pass.
CREATE TABLE summed_traffic_counts (
  team_space TEXT NOT NULL PRIMARY KEY,
  document TEXT NOT NULL
);

-- The divergence decisions journal (E2.10): one decision per row, appended in position order, never rewritten; the
-- path of the field as a JSON array of names.
CREATE TABLE divergence_decisions (
  position INTEGER NOT NULL PRIMARY KEY,
  team_space TEXT NOT NULL,
  api TEXT NOT NULL,
  version TEXT NOT NULL,
  operation TEXT NOT NULL,
  part TEXT NOT NULL,
  location TEXT NOT NULL,
  field TEXT NOT NULL,
  rule TEXT NOT NULL,
  choice TEXT NOT NULL,
  decider TEXT NOT NULL,
  decided_at TEXT NOT NULL
);

CREATE INDEX divergence_decisions_journal ON divergence_decisions (team_space, position);

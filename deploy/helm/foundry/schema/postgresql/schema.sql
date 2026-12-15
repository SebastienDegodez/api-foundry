-- The state Foundry produces, kept in PostgreSQL when the instance's storage mode is postgresql (PRD of the portal §12),
-- shared by every replica. The desired state, declarative: Atlas compares it with the database and applies the
-- difference (the chart's schema Job, before Foundry starts). Foundry never applies it: it reads the version below at
-- start and refuses to start on another one. What a person writes and Microcks reads (contracts, examples, generation
-- rules, pages, team settings) stays in git and never has a table here.

-- The version of this schema, one per dialect: the default of its only column, so that the schema alone carries it, no
-- row needed. Raise it with every change of this file, together with the version Foundry expects.
CREATE TABLE foundry_schema (
  version bigint NOT NULL DEFAULT 1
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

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

<!-- markdownlint-disable-file -->
---
adr: 1
title: Clean Architecture layers as Maven modules, enforced by ArchUnit
status: Accepted
chosen: one Maven module per layer, dependencies pointing inward
decision: >
  We split the reactor into foundry-domain, foundry-application, foundry-infrastructure and two
  composition roots (foundry-app, foundry-cli). Domain and application stay Java-only; ArchUnit
  tests in foundry-app fail the build when a dependency points outward.
supersedes: null
date: 2026-11-11
ratified_by: sebastiendegodez 2026-11-11
---

# ADR-001 — Clean Architecture layers as Maven modules, enforced by ArchUnit

**Date:** 2026-11-11
**Status:** Accepted
**Deciders:** sebastiendegodez

## Context
Foundry must stay testable without Quarkus, Microcks or an AI engine, and the core must be embeddable
later (Microcks v2 plugin, PRD §14). Package conventions alone drift; the build has to refuse violations.

## Decision
- `foundry-domain` → Java platform only.
- `foundry-application` → `foundry-domain`.
- `foundry-infrastructure` → `foundry-application`, `foundry-domain`.
- `foundry-app` (Quarkus) and `foundry-cli` → `foundry-application`, `foundry-infrastructure`; they are the only composition roots.
- `ArchitectureTest` in `foundry-app` enforces these rules during `mvn verify`.

## Consequences
- Quarkus and adapter libraries never appear in domain or application code.
- CLI classes are not covered by `ArchitectureTest` until a dedicated setup sees both entry points.

## Evidence
Introduced in #65 (repository skeleton and CI); see [ARCHITECTURE.md](../../ARCHITECTURE.md).

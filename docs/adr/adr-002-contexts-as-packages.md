<!-- markdownlint-disable-file -->
---
adr: 2
title: Bounded contexts as packages inside layer modules
status: Proposed
chosen: layer first, then context — io.github.qa.foundry.<layer>.<context>
decision: >
  Bounded contexts become packages inside the existing layer modules, not separate Maven modules.
  A context gets its own module only for a concrete reason, such as Microcks v2 embedding the test
  design core as a library.
supersedes: null
date: 2026-11-15
ratified_by: null
---

# ADR-002 — Bounded contexts as packages inside layer modules

**Date:** 2026-11-15
**Status:** Proposed
**Deciders:** —

## Context
The [domain model proposal](../design/domain-model.md) defines nine bounded contexts. One team ships one
deployable; a module per context would multiply POMs without a consumer that needs the split.

## Decision
- Packages follow `io.github.qa.foundry.<layer>.<context>` (for example `domain.proposal`, `application.proposal.command`).
- The package prefix matches the Maven module, so ADR-001 rules stay valid.
- ArchUnit protects context boundaries (planned rules R1–R9 in the domain model proposal).

## Consequences
- Extracting a context into a module later does not require inverting packages.
- Context isolation relies on ArchUnit rules that do not exist yet.

## Evidence
Proposed in #71; not ratified.

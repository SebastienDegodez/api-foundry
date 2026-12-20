import type { ApiChange, Catalogue, CatalogueApi, CatalogueAudit, CatalogueCounts, CatalogueDivergences, CatalogueExamples, CatalogueOwner, CatalogueProposal, CatalogueReliability, CatalogueScope, RecentChange, RecentDivergence } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { CatalogueGateway } from './CatalogueGateway';
import { ageText, dayAndTime, groupedText, versionText } from '../../shared/kernel/written';
import { auditText, countText, divergencesText, ownerText, protocolText } from '../../shared/kernel/apiFacts';

export { auditText, divergencesText, ownerText, protocolText };
// The catalogue of the portal (FR-101, FR-102) as pure functions: what Karim reads of each API Foundry listed. Every rule
// (which APIs, which version, who owns them) is Foundry's: the page only writes its answers.

// When Microcks imported the API, in the person's time: « importée le 2026-12-09 à 10:12 »; unknown without a date.
export function importText(label: Label, importedAt: string | null | undefined): string {
  const imported = dayAndTime(importedAt);
  return imported ? label('ui.catalogue.imported', ...imported) : label('ui.catalogue.importedUnknown');
}

// The date of the last verification in the person's time (NFR-03), « 2026-12-10 09:00 »; none before the first one.
export function verifiedOnText(verifiedAt: string | null): string | null {
  return dayAndTime(verifiedAt)?.join(' ') ?? null;
}

// The dated review of the proposed contract of an API without contract (EP-001-S15, FR-107, NFR-03): « contrat proposé :
// en revue depuis le 2026-12-04 », « accepté le … », « rejeté le … », by the day of the person; never the reason of a
// rejection nor who decided, which Foundry does not send (NFR-02). None for an API with a contract.
export function proposalText(label: Label, proposal: CatalogueProposal | null | undefined): string | null {
  return proposal ? label(`ui.catalogue.proposal.${proposal.state}`, dayAndTime(proposal.at)?.[0] ?? '') : null;
}

// Only a REST API has the OpenAPI contract the audit and the traffic counts read: an Events or GraphQL API has no audit
// line and no divergence line (EP-001-S16, Q1).
const OPENAPI_PROTOCOL = 'REST';

// An Events API counts its examples as messages (AC-maquette-1 of EP-001-S13).
const EVENTS_PROTOCOL = 'EVENT';

// The examples of an API as Foundry counted them (FR-102, FR-104). Once some are verified, reviewed by a person and their
// last test in Microcks passed (EP-001-S13): « 48 exemples vérifiés dans Microcks au 2026-12-08 », « 12 messages exemples
// vérifiés au … » for an Events API, dated by the day of the most recent of those tests. Otherwise those a person reviewed
// and a merged pull request delivered (EP-001-S07): « 12 exemples relus et livrés au 2026-12-08 », dated by the day the
// last of them merged, or « aucun exemple relu et livré »; nothing that is not verified is written « vérifié ». Never those
// the team's rule accepted.
export function examplesText(label: Label, examples: CatalogueExamples | null | undefined, protocol: string): string {
  const verified = examples?.verified ?? 0;
  if (verified > 0) {
    const counted = countText(label, protocol === EVENTS_PROTOCOL ? 'ui.catalogue.examples.verifiedMessages' : 'ui.catalogue.examples.verified', verified);
    const replayed = dayAndTime(examples?.verifiedAt)?.[0];
    return replayed ? label('ui.catalogue.examples.dated', counted, replayed) : counted;
  }
  const reviewed = examples?.reviewed ?? 0;
  const counted = countText(label, 'ui.catalogue.examples', reviewed);
  const day = dayAndTime(examples?.deliveredAt)?.[0];
  return reviewed > 0 && day ? label('ui.catalogue.examples.dated', counted, day) : counted;
}

// The tone of a fact on the card of an API, the dot before it: nothing to look at, something to look at, or nothing to say
// yet (never audited, no traffic observed, no example).
export type FactTone = 'ok' | 'warn' | 'none';

// The divergences of an API to look at: those its team did not accept, as Foundry counted them; none without traffic.
function divergencesTone(divergences: CatalogueDivergences | null | undefined): FactTone {
  if (!divergences || divergences.ageMinutes === null || divergences.breaking === null || divergences.nonBreaking === null) {
    return 'none';
  }
  return divergences.breaking + divergences.nonBreaking > (divergences.accepted ?? 0) ? 'warn' : 'ok';
}

// An audit to look at: an error, or a failure; nothing to say while never audited.
function auditTone(audit: CatalogueAudit | null | undefined): FactTone {
  if (dayAndTime(audit?.failedAt) || (audit?.errors ?? 0) > 0) {
    return 'warn';
  }
  return dayAndTime(audit?.auditedAt) ? 'ok' : 'none';
}

export type CatalogueRow = {
  key: string;
  name: string;
  protocol: string;
  // The protocol as Foundry names it, in lower case, for its colour: « rest », « event », « graphql ».
  protocolKey: string;
  owner: string;
  kind: CatalogueOwner['kind'];
  version: string;
  // What its contract says of it, as written and never interpreted; none when it says nothing (EP-001-S18).
  description: string | null;
  // When Microcks imported it, or « sans contrat » for an API seen only in the traffic.
  imported: string;
  // None for an API whose contract is never audited.
  audit: string | null;
  auditFailed: boolean;
  // The dated review of its proposed contract, which opens it; none for an API with a contract.
  proposal: string | null;
  // None for an API whose traffic is never measured against an OpenAPI contract.
  divergences: string | null;
  // Whether it has a page of its operations: a REST API with a contract (FR-103) or an Events API, its operations by their
  // direction (EP-001-S24); never a GraphQL one.
  operations: boolean;
  examples: string;
  // The tone of each fact; none for a fact the card does not show.
  divergencesTone: FactTone | null;
  auditTone: FactTone | null;
  examplesTone: FactTone;
  // « changement cassant » while a version proposed of it breaks a consumer (EP-001-S21); none otherwise.
  breaking: string | null;
};

// One row per API, in the order Foundry listed them, labelled with its protocol, with the dated summary of its audit; an
// API without contract with the dated review of its proposed contract instead of an import date; and its contract /
// traffic divergences and its examples reviewed and delivered. An Events or GraphQL API has neither audit nor divergences.
export function catalogueRows(label: Label, apis: CatalogueApi[]): CatalogueRow[] {
  return apis.map(api => {
    const openApi = api.protocol === OPENAPI_PROTOCOL;
    return {
      key: `${api.name} ${api.version}`,
      name: api.name,
      protocol: protocolText(label, api.protocol),
      owner: ownerText(label, api.owner),
      kind: api.owner.kind,
      version: versionText(api.version),
      description: api.description || null,
      imported: api.proposedContract ? label('ui.catalogue.withoutContract') : importText(label, api.importedAt),
      audit: openApi ? auditText(label, api.audit) : null,
      auditFailed: openApi && Boolean(dayAndTime(api.audit?.failedAt)),
      proposal: proposalText(label, api.proposedContract),
      divergences: openApi ? divergencesText(label, api.divergences) : null,
      operations: (openApi || api.protocol === EVENTS_PROTOCOL) && !api.proposedContract,
      examples: examplesText(label, api.examples, api.protocol),
      protocolKey: api.protocol.toLowerCase(),
      divergencesTone: openApi ? divergencesTone(api.divergences) : null,
      auditTone: openApi ? auditTone(api.audit) : null,
      examplesTone: (api.examples?.verified ?? 0) > 0 ? 'ok' : 'none',
      breaking: api.breaking ? label('ui.catalogue.breaking') : null
    };
  });
}

// The index of the catalogue for an agent (EP-002-S02, FR-202): a text file at the root of Foundry, one entry per API of the
// internal view with the address of its Markdown; the same for every internal team.
const CATALOGUE_INDEX = '/llms.txt';

export function catalogueIndexUrl(gateway: Pick<CatalogueGateway, 'url'>): string {
  return gateway.url(CATALOGUE_INDEX);
}

// How long ago the catalogue was verified, as the portal writes every age (« 8 min », « 7 j 1 h »).
export { ageText };

// When the catalogue was last verified, as Foundry dated it (NFR-03): « vérifié il y a 8 min », or « ancienne · vérifié il
// y a 7 j 1 h » once Foundry finds it stale; nothing before the first verification.
export function verificationText(label: Label, catalogue: Pick<Catalogue, 'ageMinutes' | 'stale'>): string | null {
  if (catalogue.ageMinutes === null) {
    return null;
  }
  const verified = label('ui.catalogue.verified', ageText(label, catalogue.ageMinutes));
  return catalogue.stale ? label('ui.catalogue.stale', verified) : verified;
}

// With its verdict, « cassant » or « compatible », as diff.classifier v1 counted its breaking changes.
// With, under it, what the version proposed changes in one sentence (EP-001-S21); none when Foundry says nothing of it.
export type RecentChangeLine = { key: string; api: string; text: string; breaking: boolean; verdict: string; said: string | null };

// The « Changements récents » panel (FR-301, NFR-03): one line per comparison Foundry kept, in its order (the most recent
// first), « acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09 », its breaking changes always written, 0 included,
// as diff.classifier v1 counted them; the page counts nothing again.
// The change Foundry chose is written with the words of the « Changements » page (written), then « et 2 autres
// changements » when it found others (EP-001-S21, Q1).
export function recentChangeLines(label: Label, changes: RecentChange[], written: (change: ApiChange) => string): RecentChangeLine[] {
  // Two pull requests may propose the same version in one pass: the rank tells their lines apart.
  return changes.map((change, rank) => ({
    key: `${rank} ${change.api} ${change.proposedVersion}`,
    api: change.api,
    text: label('ui.catalogue.recent.line', change.api, versionText(change.currentVersion), versionText(change.proposedVersion),
      change.breaking, dayAndTime(change.comparedAt)?.[0] ?? ''),
    breaking: change.breaking > 0,
    verdict: label(change.breaking > 0 ? 'ui.catalogue.recent.breaking' : 'ui.catalogue.recent.compatible'),
    said: saidText(label, change, written)
  }));
}

function saidText(label: Label, change: RecentChange, written: (change: ApiChange) => string): string | null {
  if (!change.headline) {
    return null;
  }
  const said = written(change.headline);
  const others = change.otherChanges ?? 0;
  return others > 0 ? label(`ui.catalogue.recent.others.${others === 1 ? 'one' : 'many'}`, said, groupedText(others)) : said;
}

// A divergence line of the « Changements récents » panel (EP-001-S21, Q3): « acme-orders · GET /orders/{id} · status : une
// valeur hors de son enum · 2026-12-08 », dated by the day Foundry first saw it, each opening the « Changements » page of
// its API; in Foundry's order, the most recent first.
export type RecentDivergenceLine = { key: string; api: string; text: string; verdict: string };

export function recentDivergenceLines(label: Label, divergences: RecentDivergence[] | null | undefined): RecentDivergenceLine[] {
  return (divergences ?? []).map((divergence, rank) => ({
    key: `${rank} ${divergence.api} ${divergence.operation} ${divergence.rule} ${divergence.part} ${divergence.field}`,
    api: divergence.api,
    text: label('ui.catalogue.recent.divergence.line', divergence.api, divergence.operation,
      label(`ui.audit.rule.${divergence.rule}`, divergence.field || divergence.part), dayAndTime(divergence.seenAt)?.[0] ?? ''),
    verdict: label('ui.catalogue.recent.divergence')
  }));
}

// What the header of the catalogue counts, as Foundry counted it under the filters chosen (EP-001-S19, FR-101): « 24 API ·
// 6 équipes »; nothing from a Foundry that does not count.
export function countsText(label: Label, counts: CatalogueCounts | null | undefined): string | null {
  return counts
    ? label('ui.catalogue.counts', countText(label, 'ui.catalogue.count.apis', counts.apis), countText(label, 'ui.catalogue.count.teams', counts.teams))
    : null;
}

// A scope chip with the number of APIs Foundry counted for it under the other filters (EP-001-S19): « Mes API · 12 »; its
// label alone from a Foundry that does not count.
export function scopeText(label: Label, scope: CatalogueScope, counts: CatalogueCounts | null | undefined): string {
  const named = label(`ui.catalogue.scope.${scope}`);
  return counts ? label('ui.catalogue.scope.counted', named, counts.scopes[scope]) : named;
}

// A line of the « Fiabilité du catalogue » panel: what it counts and Foundry's count.
export type ReliabilityLine = { key: string; label: string; value: string };

// The « Fiabilité du catalogue » panel (EP-001-S20, FR-102, FR-104): « Contrats confrontés au trafic 21 / 24 », « Exemples
// rejoués dans Microcks 1 312 » (the thousands set apart by a narrow space), « API avec propriétaire 19 / 24 », as Foundry counted them over the whole catalogue; no
// line before the first pass. Foundry does not count the agents connected to its MCP server yet: no line for them.
export function reliabilityLines(label: Label, reliability: CatalogueReliability | null | undefined): ReliabilityLine[] | null {
  if (!reliability) {
    return null;
  }
  const share = (counted: { count: number; of: number }) => label('ui.catalogue.reliability.share', groupedText(counted.count), groupedText(counted.of));
  return [
    { key: 'trafficConfronted', label: label('ui.catalogue.reliability.trafficConfronted'), value: share(reliability.trafficConfronted) },
    { key: 'replayedExamples', label: label('ui.catalogue.reliability.replayedExamples'), value: groupedText(reliability.replayedExamples) },
    { key: 'owned', label: label('ui.catalogue.reliability.owned'), value: share(reliability.owned) }
  ];
}

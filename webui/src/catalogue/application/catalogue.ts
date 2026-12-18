import type { Catalogue, CatalogueApi, CatalogueAudit, CatalogueDivergences, CatalogueExamples, CatalogueOwner, CatalogueProposal, RecentChange } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { CatalogueGateway } from './CatalogueGateway';
import { ageText, dayAndTime, versionText } from '../../shared/kernel/written';
// The catalogue of the portal (FR-101, FR-102) as pure functions: what Karim reads of each API Foundry listed. Every rule
// (which APIs, which version, who owns them) is Foundry's: the page only writes its answers.

// The owner as people read it: its teams, « API commune », or « propriétaire inconnu », never common when unknown.
export function ownerText(label: Label, owner: CatalogueOwner): string {
  if (owner.kind === 'unknown') {
    return label('ui.catalogue.owner.unknown');
  }
  return owner.kind === 'team' ? owner.teams.join(', ') : label('ui.catalogue.owner.common');
}

// When Microcks imported the API, in the person's time: « importée le 2026-12-09 à 10:12 »; unknown without a date.
export function importText(label: Label, importedAt: string | null | undefined): string {
  const imported = dayAndTime(importedAt);
  return imported ? label('ui.catalogue.imported', ...imported) : label('ui.catalogue.importedUnknown');
}

// The date of the last verification in the person's time (NFR-03), « 2026-12-10 09:00 »; none before the first one.
export function verifiedOnText(verifiedAt: string | null): string | null {
  return dayAndTime(verifiedAt)?.join(' ') ?? null;
}

// A count of the audit as the message files write it: zero, one or many (« 0 erreur » in French, « 0 errors » in English).
const COUNT_FORMS: Record<number, string> = { 0: 'zero', 1: 'one' };

function countText(label: Label, key: string, count: number, ...before: unknown[]): string {
  return label(`${key}.${COUNT_FORMS[count] ?? 'many'}`, ...before, count);
}

// The dated summary of the last audit of an API as Foundry kept it (EP-001-S03, FR-102, NFR-03): « audit : 2 erreurs,
// 5 avertissements · audité le 2026-12-09 à 10:20 », followed by « · dernier audit en échec le … » after a failure;
// « audit en échec le … » when no audit succeeded; « pas encore audité » otherwise. A dated fact, never its detail.
export function auditText(label: Label, audit: CatalogueAudit | null | undefined): string {
  const audited = dayAndTime(audit?.auditedAt);
  const failed = dayAndTime(audit?.failedAt);
  const summary = audited && audit
    ? label('ui.catalogue.audit.summary', countText(label, 'ui.catalogue.audit.errors', audit.errors ?? 0),
      countText(label, 'ui.catalogue.audit.warnings', audit.warnings ?? 0), ...audited)
    : null;
  if (summary) {
    return failed ? label('ui.catalogue.audit.lastFailed', summary, ...failed) : summary;
  }
  return failed ? label('ui.catalogue.audit.failed', ...failed) : label('ui.catalogue.audit.notYet');
}

// The dated review of the proposed contract of an API without contract (EP-001-S15, FR-107, NFR-03): « contrat proposé :
// en revue depuis le 2026-12-04 », « accepté le … », « rejeté le … », by the day of the person; never the reason of a
// rejection nor who decided, which Foundry does not send (NFR-02). None for an API with a contract.
export function proposalText(label: Label, proposal: CatalogueProposal | null | undefined): string | null {
  return proposal ? label(`ui.catalogue.proposal.${proposal.state}`, dayAndTime(proposal.at)?.[0] ?? '') : null;
}

// The contract / traffic divergences of an API as Foundry counted them (EP-001-S10, FR-102, NFR-02, NFR-03): « 0 écart
// contrat / trafic · vérifié il y a 2 h », « 1 écart cassant · 3 non cassants, dont 1 accepté · vérifié il y a 40 min »
// (the accepted ones only once there is one), or « pas de trafic observé », never « 0 écart », when no traffic was
// observed. A dated fact, never a verdict nor a value of the traffic; the page counts nothing again.
export function divergencesText(label: Label, divergences: CatalogueDivergences | null | undefined): string {
  if (!divergences || divergences.ageMinutes === null || divergences.breaking === null || divergences.nonBreaking === null) {
    return label('ui.catalogue.divergences.notObserved');
  }
  const { breaking, nonBreaking } = divergences;
  const accepted = divergences.accepted ?? 0;
  const counts = breaking + nonBreaking === 0
    ? label('ui.catalogue.divergences.none')
    : label('ui.catalogue.divergences.counts', countText(label, 'ui.catalogue.divergences.breaking', breaking),
      countText(label, 'ui.catalogue.divergences.nonBreaking', nonBreaking));
  const found = accepted > 0 ? countText(label, 'ui.catalogue.divergences.accepted', accepted, counts) : counts;
  return label('ui.catalogue.divergences.checked', found, label('ui.catalogue.verified', ageText(label, divergences.ageMinutes)));
}

// The label of a protocol on the page (FR-101): « REST », « Événements », « GraphQL ».
export function protocolText(label: Label, protocol: string): string {
  return label(`ui.catalogue.protocol.${protocol}`);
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
  // Whether it has a page of its operations: a REST API with a contract (FR-103), never an Events nor a GraphQL one.
  operations: boolean;
  examples: string;
  // The tone of each fact; none for a fact the card does not show.
  divergencesTone: FactTone | null;
  auditTone: FactTone | null;
  examplesTone: FactTone;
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
      operations: openApi && !api.proposedContract,
      examples: examplesText(label, api.examples, api.protocol),
      protocolKey: api.protocol.toLowerCase(),
      divergencesTone: openApi ? divergencesTone(api.divergences) : null,
      auditTone: openApi ? auditTone(api.audit) : null,
      examplesTone: (api.examples?.verified ?? 0) > 0 ? 'ok' : 'none'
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
export type RecentChangeLine = { key: string; api: string; text: string; breaking: boolean; verdict: string };

// The « Changements récents » panel (FR-301, NFR-03): one line per comparison Foundry kept, in its order (the most recent
// first), « acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09 », its breaking changes always written, 0 included,
// as diff.classifier v1 counted them; the page counts nothing again.
export function recentChangeLines(label: Label, changes: RecentChange[]): RecentChangeLine[] {
  // Two pull requests may propose the same version in one pass: the rank tells their lines apart.
  return changes.map((change, rank) => ({
    key: `${rank} ${change.api} ${change.proposedVersion}`,
    api: change.api,
    text: label('ui.catalogue.recent.line', change.api, versionText(change.currentVersion), versionText(change.proposedVersion),
      change.breaking, dayAndTime(change.comparedAt)?.[0] ?? ''),
    breaking: change.breaking > 0,
    verdict: label(change.breaking > 0 ? 'ui.catalogue.recent.breaking' : 'ui.catalogue.recent.compatible')
  }));
}

import type { Catalogue, CatalogueApi, CatalogueAudit, CatalogueOwner, CatalogueProposal, RecentChange } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { dayAndTime, versionText } from '../../shared/kernel/written';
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

function countText(label: Label, key: string, count: number): string {
  return label(`${key}.${COUNT_FORMS[count] ?? 'many'}`, count);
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

export type CatalogueRow = {
  key: string;
  name: string;
  owner: string;
  kind: CatalogueOwner['kind'];
  version: string;
  // When Microcks imported it, or « sans contrat » for an API seen only in the traffic.
  imported: string;
  audit: string;
  auditFailed: boolean;
  // The dated review of its proposed contract, which opens it; none for an API with a contract.
  proposal: string | null;
};

// One row per API, in the order Foundry listed them, with the dated summary of its audit; an API without contract with
// the dated review of its proposed contract instead of an import date.
export function catalogueRows(label: Label, apis: CatalogueApi[]): CatalogueRow[] {
  return apis.map(api => ({
    key: `${api.name} ${api.version}`,
    name: api.name,
    owner: ownerText(label, api.owner),
    kind: api.owner.kind,
    version: versionText(api.version),
    imported: api.proposedContract ? label('ui.catalogue.withoutContract') : importText(label, api.importedAt),
    audit: auditText(label, api.audit),
    auditFailed: Boolean(dayAndTime(api.audit?.failedAt)),
    proposal: proposalText(label, api.proposedContract)
  }));
}

const MINUTES_A_DAY = 24 * 60;

// How long ago the catalogue was verified, in the two largest units that follow each other, a zero one left out:
// « 8 min », « 7 j », « 7 j 1 h », « 1 h 5 min ».
export function ageText(label: Label, ageMinutes: number): string {
  const units: [number, string][] = [
    [Math.floor(ageMinutes / MINUTES_A_DAY), 'ui.catalogue.age.days'],
    [Math.floor((ageMinutes % MINUTES_A_DAY) / 60), 'ui.catalogue.age.hours'],
    [ageMinutes % 60, 'ui.catalogue.age.minutes']
  ];
  const largest = units.findIndex(([count]) => count > 0);
  if (largest < 0) {
    return label('ui.catalogue.age.minutes', 0);
  }
  return units.slice(largest, largest + 2).filter(([count]) => count > 0).map(([count, key]) => label(key, count)).join(' ');
}

// When the catalogue was last verified, as Foundry dated it (NFR-03): « vérifié il y a 8 min », or « ancienne · vérifié il
// y a 7 j 1 h » once Foundry finds it stale; nothing before the first verification.
export function verificationText(label: Label, catalogue: Pick<Catalogue, 'ageMinutes' | 'stale'>): string | null {
  if (catalogue.ageMinutes === null) {
    return null;
  }
  const verified = label('ui.catalogue.verified', ageText(label, catalogue.ageMinutes));
  return catalogue.stale ? label('ui.catalogue.stale', verified) : verified;
}

export type RecentChangeLine = { key: string; api: string; text: string; breaking: boolean };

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
    breaking: change.breaking > 0
  }));
}

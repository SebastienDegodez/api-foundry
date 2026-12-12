import type { Catalogue, CatalogueApi, CatalogueAudit, CatalogueOwner } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
// The catalogue of the portal (FR-101, FR-102) as pure functions: what Karim reads of each API Foundry listed. Every rule
// (which APIs, which version, who owns them) is Foundry's: the page only writes its answers.

// The owner as people read it: its teams, « API commune », or « propriétaire inconnu », never common when unknown.
export function ownerText(label: Label, owner: CatalogueOwner): string {
  if (owner.kind === 'unknown') {
    return label('ui.catalogue.owner.unknown');
  }
  return owner.kind === 'team' ? owner.teams.join(', ') : label('ui.catalogue.owner.common');
}

// The version as Microcks names it, written « v2.3.0 » when it starts with a digit.
export function versionText(version: string): string {
  return /^\d/.test(version) ? `v${version}` : version;
}

const twoDigits = (value: number) => String(value).padStart(2, '0');

// The day and the time of an instant in the person's time zone, « 2026-12-09 » and « 10:12 »; none without a readable one.
function dayAndTime(instant: string | null | undefined): [string, string] | null {
  const at = new Date(instant ?? '');
  if (!instant || Number.isNaN(at.getTime())) {
    return null;
  }
  return [`${at.getFullYear()}-${twoDigits(at.getMonth() + 1)}-${twoDigits(at.getDate())}`, `${twoDigits(at.getHours())}:${twoDigits(at.getMinutes())}`];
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

export type CatalogueRow = {
  key: string;
  name: string;
  owner: string;
  kind: CatalogueOwner['kind'];
  version: string;
  imported: string;
  audit: string;
  auditFailed: boolean;
};

// One row per API, in the order Foundry listed them, with the dated summary of its audit.
export function catalogueRows(label: Label, apis: CatalogueApi[]): CatalogueRow[] {
  return apis.map(api => ({
    key: `${api.name} ${api.version}`,
    name: api.name,
    owner: ownerText(label, api.owner),
    kind: api.owner.kind,
    version: versionText(api.version),
    imported: importText(label, api.importedAt),
    audit: auditText(label, api.audit),
    auditFailed: Boolean(dayAndTime(api.audit?.failedAt))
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

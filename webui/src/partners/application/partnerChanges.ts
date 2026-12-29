// The breaking changes a partner reads (FR-609, FR-607): their notices on the portal of the company, and the « Changements »
// page of an API, each change with its published migration guide. Foundry already left out what no partner may read: the
// page only words what it is given.
import type { ApiChange, PartnerCatalogue, PartnerChange, PartnerChanges, PartnerVersionChanges } from '../../shared/kernel/foundry';
import { changeText } from '../../shared/kernel/changes';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import { versionText } from '../../shared/kernel/written';
import type { PartnerPortalGateway } from './PartnersGateway';
import { changesHash } from './partners';

// One notice, « Changement cassant sur acme-payments · refunds.create · 2026-12-15 », leading to the changes of its API.
export type PartnerNoticeLine = { text: string; href: string };

export function partnerNotices(labels: Labels, catalogue: PartnerCatalogue): PartnerNoticeLine[] {
  return (catalogue.notices ?? []).map(({ api, operation, publishedOn }) =>
    ({ text: labelOf(labels, 'ui.partnerPortal.notice', api, operation, publishedOn), href: changesHash(api) }));
}

export function readPartnerChanges(api: PartnerPortalGateway, name: string): Promise<PartnerChanges> {
  return api.partnerChanges(name);
}

export type PartnerCall = { title: string; code: string };
export type PartnerChangeBlock = {
  // Its place on the page and its words: two changes may read the same.
  key: string;
  // « reason devient obligatoire dans refunds.create ».
  text: string;
  explanation: string | null;
  // « Avant (v2.3.0) » and « Après (v3.0.0) »; none where the guide holds none a partner may read.
  before: PartnerCall | null;
  after: PartnerCall | null;
  // « aucun exemple d'appel n'est publié pour ce changement », the same words whether the guide has none or has one no partner may read.
  noCall: string | null;
  // « cette opération n'existe plus dans v3.0.0 », when the guide has a call before and none after.
  removed: string | null;
  // « relu par l'équipe propriétaire le 2026-12-15 », never who.
  reviewed: string;
};
export type PartnerVersionBlock = {
  // Its place on the page and its title: two proposals may bring the same version.
  key: string;
  // « v2.3.0 → v3.0.0 (proposée) », without the mark once merged.
  title: string;
  // « v2.3.0 servie jusqu'au 2027-03-31 », none while no date is announced.
  served: string | null;
  changes: PartnerChangeBlock[];
};

// The path of a field, the place « body » left out: « customer.email », « lines[].sku ».
function fieldPath(location: string[]): string {
  return location.slice(location[0] === 'body' ? 1 : 0).join('.').replaceAll('.[]', '[]');
}

// A change as a partner reads it, with the operation it touches. One whose value Foundry left out for the company says what
// changed without it: « une valeur retirée de l'énumération reason de la requête dans refunds.create ».
function partnerChangeText(labels: Labels, operation: string, change: ApiChange): string {
  if (change.kind === 'operation') {
    return labelOf(labels, 'ui.partnerPortal.changes.removed', operation);
  }
  const field = fieldPath(change.location);
  const unsaid = `ui.partnerPortal.changes.unsaid.${change.kind}.${change.part === 'request' ? 'request' : 'response'}.${change.sign}`;
  if (change.value === '' && unsaid in labels) {
    return labelOf(labels, 'ui.partnerPortal.changes.in', labelOf(labels, unsaid, field || change.location.join('.')), operation);
  }
  return change.kind === 'required' && change.sign === 'added' && change.part === 'request' && field
    ? labelOf(labels, 'ui.partnerPortal.changes.required', field, operation)
    : labelOf(labels, 'ui.partnerPortal.changes.in', changeText(labels, change), operation);
}

function changeBlock(labels: Labels, version: PartnerVersionChanges, { operation, change, guide }: PartnerChange, place: number): PartnerChangeBlock {
  const text = partnerChangeText(labels, operation, change);
  const proposed = versionText(version.proposedVersion);
  return {
    key: `${place} ${text}`,
    text,
    explanation: guide.explanation,
    before: guide.before === null ? null : { title: labelOf(labels, 'ui.migrationGuides.before', versionText(version.currentVersion)), code: guide.before },
    after: guide.after === null ? null : { title: labelOf(labels, 'ui.migrationGuides.after', proposed), code: guide.after },
    noCall: guide.before === null && guide.after === null ? labelOf(labels, 'ui.partnerPortal.changes.noCall') : null,
    removed: guide.before !== null && guide.after === null ? labelOf(labels, 'ui.migrationGuides.removed', proposed) : null,
    reviewed: labelOf(labels, 'ui.partnerPortal.example.reviewed', guide.reviewedOn)
  };
}

export function partnerVersionBlocks(labels: Labels, changes: PartnerChanges): PartnerVersionBlock[] {
  return changes.versions.map((version, place) => {
    const current = versionText(version.currentVersion);
    const versions = labelOf(labels, 'ui.changes.versions', current, versionText(version.proposedVersion));
    const title = version.proposed ? labelOf(labels, 'ui.partnerPortal.changes.proposed', versions) : versions;
    return {
      key: `${place} ${title}`,
      title,
      served: version.servedUntil === null ? null : labelOf(labels, 'ui.calendar.servedUntil', current, version.servedUntil),
      changes: version.changes.map((change, rank) => changeBlock(labels, version, change, rank))
    };
  });
}

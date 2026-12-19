// The « Changements » page of an API (FR-301, NFR-03) as pure functions: each version proposed before its merge, compared
// with the version in force, its changes by operation. Every rule (which pull requests, which versions, which verdict) is
// Foundry's and diff.classifier v1's: the page only writes their answers, it classifies and reclassifies nothing.
import { changeText } from '../../shared/kernel/changes';
import type { ApiChange, ApiChanges, OperationChanges, TrafficSamples, VersionComparison, VersionReplay } from '../../shared/kernel/foundry';
import type { ApiChangesGateway } from './ApiChangesGateway';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import { dayAndTime, versionText } from '../../shared/kernel/written';

// The migration guide published under a breaking change (FR-304): « Guide de migration : status sans PENDING », the call
// before and after as the owner team accepted them, the example they are drawn from, « relu par orders-team le
// 2026-12-08 », and « ancien » beyond the threshold of the instance (NFR-03).
export type GuideCode = { title: string; code: string };
export type GuideBlock = {
  title: string;
  before: GuideCode | null;
  after: GuideCode | null;
  removed: string | null;
  example: string | null;
  reviewed: string;
  stale: string | null;
};
// guide: the guide published of a breaking change; unpublished: « guide de migration non publié » for a breaking change
// whose guide is in review or rejected; both none for a compatible or risky change.
export type ChangeRow = { key: string; text: string; verdict: string; label: string; guide: GuideBlock | null; unpublished: string | null };
// consumers: « billing-service, checkout-service », the services seen calling the operation in the traffic (FR-303), or
// « aucun consommateur vu dans le trafic »; seen is false then.
// samples: « 5 échantillons de trafic · 1 240 appels représentés · le 2026-12-09 », the traffic samples the replay writes
// for the operation (FR-302), or « pas de trafic observé »; null for an operation no replay sampled.
export type OperationBlock = {
  key: string;
  operation: string;
  path: string | null;
  rows: ChangeRow[];
  consumers: string;
  seen: boolean;
  samples: string | null;
};
// The replay pull request of the version proposed (FR-302): « PR de rejeu ouverte le 2026-12-10 », its address, then its
// examples, « 61 exemples, pas encore importés » or « 61 exemples disponibles sur le mock de la v3.0.0 depuis le … », and
// those of removed operations, not replayed, apart (Q1).
export type ReplayBlock = { opened: string; address: string; examples: string; imported: boolean; withdrawn: string | null };
export type ComparisonBlock = {
  key: string;
  versions: string;
  merged: boolean;
  // The sentence of its state, the text of the link: the pull request that proposes it, or « fusionnée le … ».
  stateText: string;
  address: string;
  compared: string;
  // Why no change is listed: the classification was unavailable, or nothing changes but the version.
  note: string | null;
  operations: OperationBlock[];
  // Null while no replay pull request was opened for the version.
  replay: ReplayBlock | null;
};
// « vérifiée le 2026-12-20 à 06:00 », and « ancienne » beyond the staleness threshold of the instance (NFR-03).
export type VerificationBlock = { text: string; stale: string | null };

export { changeText };

function guideBlock(labels: Labels, change: ApiChange, comparison: VersionComparison): GuideBlock | null {
  const guide = change.guide;
  if (!guide?.published) {
    return null;
  }
  const current = versionText(comparison.currentVersion);
  const proposed = versionText(comparison.proposedVersion);
  const calls = guide.calls;
  return {
    title: labelOf(labels, 'ui.changes.guide.title', guide.explanation ?? ''),
    before: calls && { title: labelOf(labels, 'ui.migrationGuides.before', current), code: calls.before },
    after: calls?.after ? { title: labelOf(labels, 'ui.migrationGuides.after', proposed), code: calls.after } : null,
    removed: calls && calls.after === null ? labelOf(labels, 'ui.migrationGuides.removed', proposed) : null,
    example: calls && labelOf(labels, 'ui.migrationGuides.example', calls.example),
    reviewed: labelOf(labels, 'ui.migrationGuides.reviewed', guide.reviewedBy ?? '', dayAndTime(guide.reviewedAt)?.[0] ?? ''),
    stale: guide.stale ? labelOf(labels, 'ui.changes.guide.stale') : null
  };
}

function operationBlock(labels: Labels, operation: OperationChanges, comparison: VersionComparison): OperationBlock {
  return {
    key: operation.key,
    operation: operation.operation,
    path: operation.operation === operation.key ? null : operation.key,
    rows: operation.changes.map((change, rank) => ({
      key: `${rank}`,
      text: changeText(labels, change),
      verdict: change.verdict,
      label: labelOf(labels, `ui.changes.verdict.${change.verdict}`),
      guide: guideBlock(labels, change, comparison),
      unpublished: change.guide && !change.guide.published ? labelOf(labels, 'ui.migrationGuides.unpublished') : null
    })),
    consumers: operation.consumers.length > 0 ? operation.consumers.join(', ') : labelOf(labels, 'ui.changes.consumers.none'),
    seen: operation.consumers.length > 0,
    samples: samplesText(labels, operation.samples ?? null)
  };
}

function countedFrom(labels: Labels, key: string, count: number): string {
  const forms = ['zero', 'one'];
  const form = forms[count] ?? 'many';
  return labelOf(labels, `${key}.${form}`, grouped(count));
}

// 1240 as « 1 240 »: the thousands set apart by a narrow space, as the Markdown of the page writes them.
function grouped(count: number): string {
  return String(count).replace(/\B(?=(\d{3})+(?!\d))/g, '\u202F');
}

// « 5 échantillons de trafic · 1 240 appels représentés · le 2026-12-09 », or « pas de trafic observé »: counts only.
export function samplesText(labels: Labels, samples: TrafficSamples | null): string | null {
  if (!samples) {
    return null;
  }
  if (samples.calls === 0) {
    return labelOf(labels, 'ui.changes.samples.none');
  }
  return [
    countedFrom(labels, 'ui.changes.samples', samples.samples),
    countedFrom(labels, 'ui.changes.samples.calls', samples.calls),
    labelOf(labels, 'ui.changes.samples.at', dayAndTime(samples.sampledAt)?.[0] ?? '')
  ].join(' · ');
}

// « fusionnée le 2026-12-10 à 14:05 » once merged, « proposée par la pull request n°42 de acme/payments-contracts » before.
function stateText(labels: Labels, comparison: VersionComparison): string {
  const merged = comparison.state === 'merged' ? dayAndTime(comparison.mergedAt) : null;
  return merged
    ? labelOf(labels, 'ui.changes.merged', ...merged)
    : labelOf(labels, 'ui.changes.proposedBy', comparison.pullRequest.number, comparison.pullRequest.repository);
}

function noteOf(labels: Labels, comparison: VersionComparison): string | null {
  if (comparison.unavailable) {
    return labelOf(labels, 'ui.changes.unavailable');
  }
  return comparison.operations.length === 0 ? labelOf(labels, 'ui.changes.noChange') : null;
}

function counted(labels: Labels, key: string, count: number, ...parameters: unknown[]): string {
  return labelOf(labels, `${key}.${count === 1 ? 'one' : 'many'}`, count, ...parameters);
}

function replayBlock(labels: Labels, proposedVersion: string, replay: VersionReplay | null): ReplayBlock | null {
  if (!replay) {
    return null;
  }
  const imported = dayAndTime(replay.importedAt);
  return {
    opened: labelOf(labels, 'ui.changes.replay.opened', dayAndTime(replay.openedAt)?.[0] ?? ''),
    address: replay.url,
    examples: imported
      ? counted(labels, 'ui.changes.replay.imported', replay.examples, versionText(proposedVersion), ...imported)
      : counted(labels, 'ui.changes.replay.waiting', replay.examples),
    imported: imported !== null,
    withdrawn: replay.withdrawn > 0 ? counted(labels, 'ui.changes.replay.withdrawn', replay.withdrawn) : null
  };
}

// Each comparison in the order Foundry gave (the most recent first): « v2.4.1 → v3.0.0 », its state, « comparée le
// 2026-12-09 à 09:50 », and its changes under their operation, in the order of the classification.
export function comparisonBlocks(labels: Labels, comparisons: VersionComparison[]): ComparisonBlock[] {
  return comparisons.map(comparison => ({
    key: `${comparison.pullRequest.repository} ${comparison.pullRequest.number}`,
    versions: labelOf(labels, 'ui.changes.versions', versionText(comparison.currentVersion), versionText(comparison.proposedVersion)),
    merged: comparison.state === 'merged',
    stateText: stateText(labels, comparison),
    address: comparison.pullRequest.url,
    compared: labelOf(labels, 'ui.changes.compared', ...(dayAndTime(comparison.comparedAt) ?? ['', ''])),
    note: noteOf(labels, comparison),
    operations: comparison.operations.map(operation => operationBlock(labels, operation, comparison)),
    replay: replayBlock(labels, comparison.proposedVersion, comparison.replay)
  }));
}

// When the last pass verified the page, « ancienne » beyond the threshold; nothing before the first pass.
export function verificationText(labels: Labels, changes: Pick<ApiChanges, 'verifiedAt' | 'stale'>): VerificationBlock | null {
  const verified = dayAndTime(changes.verifiedAt);
  return verified
    ? { text: labelOf(labels, 'ui.changes.verified', ...verified), stale: changes.stale ? labelOf(labels, 'ui.changes.stale') : null }
    : null;
}

// What the page says without a comparison: « première version, rien à comparer · importée le 2026-12-01 à 08:00 » for the
// only version of its name, else that no proposed version is being compared; nothing when it lists one.
export function withoutComparison(labels: Labels, changes: Pick<ApiChanges, 'comparisons' | 'firstVersion' | 'importedAt'>): string | null {
  if (changes.comparisons.length > 0) {
    return null;
  }
  if (!changes.firstVersion) {
    return labelOf(labels, 'ui.changes.none');
  }
  const imported = dayAndTime(changes.importedAt);
  const importText = imported ? labelOf(labels, 'ui.catalogue.imported', ...imported) : labelOf(labels, 'ui.catalogue.importedUnknown');
  return labelOf(labels, 'ui.changes.firstVersion', importText);
}

// The address of the « Changements » page of an API written in Markdown for an agent (FR-201): the same document as the
// page, the same changes, classification and guides.
export function changesContextUrl(gateway: Pick<ApiChangesGateway, 'url'>, name: string): string {
  return gateway.url(`/api/portal/apis/${encodeURIComponent(name)}/changes.md`);
}

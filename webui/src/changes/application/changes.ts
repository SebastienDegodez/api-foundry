// The « Changements » page of an API (FR-301, NFR-03) as pure functions: each version proposed before its merge, compared
// with the version in force, its changes by operation. Every rule (which pull requests, which versions, which verdict) is
// Foundry's and diff.classifier v1's: the page only writes their answers, it classifies and reclassifies nothing.
import type { ApiChange, ApiChanges, OperationChanges, VersionComparison, VersionReplay } from '../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import { dayAndTime, versionText } from '../../shared/kernel/written';

export type ChangeRow = { key: string; text: string; verdict: string; label: string };
// consumers: « billing-service, checkout-service », the services seen calling the operation in the traffic (FR-303), or
// « aucun consommateur vu dans le trafic »; seen is false then.
export type OperationBlock = { key: string; operation: string; path: string | null; rows: ChangeRow[]; consumers: string; seen: boolean };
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

// A property added to a request is optional when diff.classifier v1 finds it compatible, and required when it finds it
// breaking: the verdict is the algorithm's, the page only chooses its words from it.
const WORDED_BY_VERDICT = ['compatible', 'breaking'];

// One change as a person reads it: « champ reason retiré de la réponse », « champ facultatif metadata ajouté à la
// requête », « PARTIALLY_REFUNDED ajoutée à l'énumération status de la réponse »; a change of another kind is written as
// the compatibility of a correction writes it.
export function changeText(labels: Labels, change: ApiChange): string {
  const field = change.location[change.location.length - 1] ?? '';
  const side = change.part === 'request' ? 'request' : 'response';
  const worded = `ui.changes.change.${change.kind}.${side}.${change.sign}`;
  const byVerdict = `${worded}.${change.verdict}`;
  if (change.sign === 'added' && WORDED_BY_VERDICT.includes(change.verdict) && byVerdict in labels) {
    return labelOf(labels, byVerdict, field, change.value);
  }
  if (worded in labels) {
    return labelOf(labels, worded, field, change.value);
  }
  return labelOf(labels, `ui.compatibility.change.${change.kind}.${change.sign}`, change.value, change.location.join('.'), change.part);
}

function operationBlock(labels: Labels, operation: OperationChanges): OperationBlock {
  return {
    key: operation.key,
    operation: operation.operation,
    path: operation.operation === operation.key ? null : operation.key,
    rows: operation.changes.map((change, rank) => ({
      key: `${rank}`,
      text: changeText(labels, change),
      verdict: change.verdict,
      label: labelOf(labels, `ui.changes.verdict.${change.verdict}`)
    })),
    consumers: operation.consumers.length > 0 ? operation.consumers.join(', ') : labelOf(labels, 'ui.changes.consumers.none'),
    seen: operation.consumers.length > 0
  };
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
    operations: comparison.operations.map(operation => operationBlock(labels, operation)),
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

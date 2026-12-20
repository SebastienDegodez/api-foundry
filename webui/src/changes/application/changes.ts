// The « Changements » page of an API (FR-301, NFR-03) as pure functions: each version proposed before its merge, compared
// with the version in force, its changes by operation. Every rule (which pull requests, which versions, which verdict) is
// Foundry's and diff.classifier v1's: the page only writes their answers, it classifies and reclassifies nothing.
import { changeText } from '../../shared/kernel/changes';
import type { ApiChange, ApiChanges, ApiSubscriptions, OperationChanges, OperationSubscribers, ReplayedImpact, TrafficSamples, VersionComparison, VersionReplay } from '../../shared/kernel/foundry';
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
// consumers: « loyalty-service · vu dans le trafic, checkout-team · déclarée le 2026-12-10 », the services seen calling the
// operation in the traffic, « · abonnée » when their team is subscribed too, then the teams subscribed the traffic does not
// show (FR-303, NFR-03); or « aucun consommateur vu dans le trafic »; seen is false then.
// samples: « 5 échantillons de trafic · 1 240 appels représentés · le 2026-12-09 », the traffic samples the replay writes
// for the operation (FR-302), or « pas de trafic observé »; null for an operation no replay sampled.
// impact: the column « Impact rejoué » (FR-302, NFR-03): « 17 exemples sur 61 échouent · 2026-12-11 10:42 », or
// « compatible · … » once the replay test passed everything it replayed of the operation; « pas encore rejoué » before.
export type OperationBlock = {
  key: string;
  operation: string;
  path: string | null;
  rows: ChangeRow[];
  consumers: string;
  seen: boolean;
  samples: string | null;
  impact: string;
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

// The consumers of an operation as its row names them: those seen in the traffic first, each team once (Q3 of FR-303).
function consumersOf(labels: Labels, operation: OperationChanges, subscribers: OperationSubscribers | undefined): string[] {
  const subscribed = new Set(subscribers?.subscribed ?? []);
  return [
    ...operation.consumers.map(service =>
      labelOf(labels, subscribed.has(service) ? 'ui.changes.consumers.seenSubscribed' : 'ui.changes.consumers.seen', service)),
    ...(subscribers?.declared ?? []).map(declared =>
      labelOf(labels, 'ui.changes.consumers.declared', declared.team, dayAndTime(declared.declaredAt)?.[0] ?? ''))
  ];
}

function operationBlock(labels: Labels, operation: OperationChanges, comparison: VersionComparison, subscriptions: ApiSubscriptions | null): OperationBlock {
  const consumers = consumersOf(labels, operation, subscriptions?.operations.find(subscribers => subscribers.key === operation.key));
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
    consumers: consumers.length > 0 ? consumers.join(', ') : labelOf(labels, 'ui.changes.consumers.none'),
    seen: consumers.length > 0,
    samples: samplesText(labels, operation.samples ?? null),
    impact: impactText(labels, operation.replayed ?? null, comparison.replay)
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

// What the replay test found for one operation, before its date: the examples that fail, the samples refused, or
// « compatible » when nothing it replayed failed.
function impactParts(labels: Labels, impact: ReplayedImpact): string[] {
  const parts = [
    impact.failedExamples > 0 ? counted(labels, 'ui.changes.impact.examples', impact.failedExamples, impact.examples) : null,
    impact.refusedSamples > 0
      ? counted(labels, 'ui.changes.impact.samples', impact.refusedSamples, impact.samples,
        labelOf(labels, `ui.changes.impact.calls.${impact.refusedCalls === 1 ? 'one' : 'many'}`, grouped(impact.refusedCalls)))
      : null
  ].filter((part): part is string => part !== null);
  return parts.length > 0 ? parts : [labelOf(labels, 'ui.changes.impact.compatible')];
}

// The column « Impact rejoué » of an operation (FR-302, Q2): what the last replay test found, dated « 2026-12-11 10:42 »;
// never « compatible » without a test: « pas encore rejoué », with the date of the replay pull request when there is one.
export function impactText(labels: Labels, impact: ReplayedImpact | null, replay: VersionReplay | null): string {
  const tested = dayAndTime(replay?.testedAt);
  if (impact && tested) {
    return [...impactParts(labels, impact), labelOf(labels, 'ui.changes.impact.at', ...tested)].join(' · ');
  }
  const opened = dayAndTime(replay?.openedAt);
  return opened ? labelOf(labels, 'ui.changes.impact.notYetSince', opened[0]) : labelOf(labels, 'ui.changes.impact.notYet');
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
// 2026-12-09 à 09:50 », and its changes under their operation, in the order of the classification, each with its consumers,
// those subscribed by declaration once their subscriptions are read.
export function comparisonBlocks(labels: Labels, comparisons: VersionComparison[], subscriptions: ApiSubscriptions | null = null): ComparisonBlock[] {
  return comparisons.map(comparison => ({
    key: `${comparison.pullRequest.repository} ${comparison.pullRequest.number}`,
    versions: labelOf(labels, 'ui.changes.versions', versionText(comparison.currentVersion), versionText(comparison.proposedVersion)),
    merged: comparison.state === 'merged',
    stateText: stateText(labels, comparison),
    address: comparison.pullRequest.url,
    compared: labelOf(labels, 'ui.changes.compared', ...(dayAndTime(comparison.comparedAt) ?? ['', ''])),
    note: noteOf(labels, comparison),
    operations: comparison.operations.map(operation => operationBlock(labels, operation, comparison, subscriptions)),
    replay: replayBlock(labels, comparison.proposedVersion, comparison.replay)
  }));
}

// The subscription of the caller's team (FR-303, NFR-03): each one it declared, « refunds.create · déclaré le 2026-12-10 »
// or « toute l'API · déclaré le … », with its operation to withdraw it; and what it may subscribe to: the whole API (null),
// then each operation the comparisons change, in their order, those already subscribed left out.
// withdraw: the accessible name of its button, « Retirer l'abonnement — refunds.create · déclaré le 2026-12-10 ».
export type SubscriptionLine = { key: string; operation: string | null; text: string; withdraw: string };
export type SubscriptionChoice = { value: string; operation: string | null; label: string };
export type SubscriptionBlock = { mine: SubscriptionLine[]; choices: SubscriptionChoice[] };

export function subscriptionBlock(labels: Labels, subscriptions: ApiSubscriptions, comparisons: VersionComparison[]): SubscriptionBlock {
  const subjectOf = (operation: string | null) => operation ?? labelOf(labels, 'ui.changes.subscription.wholeApi');
  const taken = new Set(subscriptions.mine.map(mine => mine.operation));
  const operations = [...new Set(comparisons.flatMap(comparison => comparison.operations.map(operation => operation.operation)))];
  return {
    mine: subscriptions.mine.map(mine => {
      const text = labelOf(labels, 'ui.changes.subscription.mine', subjectOf(mine.operation), dayAndTime(mine.declaredAt)?.[0] ?? '');
      return { key: mine.operation ?? '', operation: mine.operation, text, withdraw: `${labelOf(labels, 'ui.changes.subscription.withdraw')} — ${text}` };
    }),
    choices: [null, ...operations].filter(operation => !taken.has(operation))
      .map(operation => ({ value: operation ?? '', operation, label: subjectOf(operation) }))
  };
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

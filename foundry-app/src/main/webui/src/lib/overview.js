// What the overview shows (PRD §19, Vue d'ensemble, E5.6), read from the
// HTTP resources: no figure is computed here that a resource does not give.

// Zone 5: the share of the open proposals' values set by algorithms and by
// AI, in whole percents, as the resource counts them (E1.8, E4.4); null
// without any value. A share above zero never rounds to 0 %, for the AI or
// the algorithms.
export function builtBy(summary) {
  if (!summary?.values) {
    return null;
  }
  const exact = (100 * (summary.aiValues ?? 0)) / summary.values;
  const ai = Math.min(Math.max(Math.round(exact), exact > 0 ? 1 : 0), exact < 100 ? 99 : 100);
  return { algorithms: 100 - ai, ai };
}

// Zone 8: each archive delivered, once, the most recent first, as the journal
// lists its entries.
export function deliveries(entries) {
  const seen = new Set();
  return entries.filter(entry => entry.delivery && !seen.has(entry.delivery.archiveName)
    && seen.add(entry.delivery.archiveName)).map(entry => entry.delivery);
}

// Zone 8: each pull request Foundry delivered, once, the most recent first, as
// the journal keeps it (E1.5, E1.13): one entry per item it delivers, its
// address as reason, and its number as the forge ends its address. It is
// merged once the journal holds the team rule's merge of that address (E4.3),
// whose reason starts with the address. The forge is read from the host, and
// the kind from the operation a correction or an update of one contract file
// is journaled under. Only an https address is linked.
const CORRECTION = 'contract correction';
const UPDATE = 'contract update';

export function forgeOf(address) {
  const host = new URL(address).hostname;
  if (host.includes('github')) {
    return 'github';
  }
  return host.endsWith('dev.azure.com') || host.endsWith('visualstudio.com') ? 'azure-devops' : host;
}

export function pullRequestKind(entry) {
  return { [CORRECTION]: 'correction', [UPDATE]: 'update' }[entry.operation] ?? 'examples';
}

export function pullRequests(entries) {
  const merged = new Set(entries.filter(entry => entry.decision === 'automatically_merged')
    .map(entry => (entry.reason ?? '').split(' · ')[0]));
  const seen = new Set();
  return entries.filter(entry => entry.decision === 'pull_request_opened' && /^https:\/\//.test(entry.reason ?? '')
    && !seen.has(entry.reason) && seen.add(entry.reason))
    .map(entry => ({ address: entry.reason, number: entry.reason.match(/(\d+)\/?$/)?.[1] ?? '',
      forge: forgeOf(entry.reason), kind: pullRequestKind(entry), merged: merged.has(entry.reason) }));
}

// Zone 9: the latest decisions of the journal, the most recent first.
export function latestEntries(entries, count = 4) {
  return entries.slice(0, count);
}

// Zone 9: how many examples the team's rule accepted on its own (E4.3), as the
// journal keeps them.
export function automaticallyAccepted(entries) {
  return entries.filter(entry => entry.decision === 'automatically_accepted').length;
}

// Zone 9: how many pull requests the team's rule merged on its own (E4.3): its
// journal keeps one entry per item of each, so each proposal counts once.
export function automaticallyMerged(entries) {
  return new Set(entries.filter(entry => entry.decision === 'automatically_merged')
    .map(entry => entry.proposalId)).size;
}

// Zone 9: the entries the team's rule wrote, not a person (E4.3).
const TEAM_RULE_ENTRIES = ['automatically_accepted', 'automatically_merged', 'automatic_merge_stopped'];

export function byTeamRule(entry) {
  return TEAM_RULE_ENTRIES.includes(entry.decision);
}

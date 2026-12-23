// What the overview shows (PRD §19, Vue d'ensemble, E5.6), read from the HTTP resources: no figure is computed here
// that a resource does not give.
import type {
  ConsumerNotice,
  ContractChange,
  DecisionEntry,
  DeliveredExample,
  DeliveredExamples,
  Delivery,
  ExampleInMicrocks,
  DivergenceFollowUps,
  OpenProposals,
  ProposedContractEntry,
  PartnerMaskDecision,
  TeamPartnerDecision,
  TeamPartnerDecisions,
  TeamRecetteDecision,
  TrafficCoverage
} from '../../shared/kernel/foundry';
import type { OverviewGateway } from './OverviewGateway';

export type BuiltBy = { algorithms: number; ai: number };

// Zone 5: the share of the open proposals' values set by algorithms and by AI, in whole percents, as the resource
// counts them (E1.8, E4.4); null without any value. A share above zero never rounds to 0 %, for the AI or the
// algorithms.
export function builtBy(summary: OpenProposals | null | undefined): BuiltBy | null {
  if (!summary?.values) {
    return null;
  }
  const exact = (100 * (summary.aiValues ?? 0)) / summary.values;
  const ai = Math.min(Math.max(Math.round(exact), exact > 0 ? 1 : 0), exact < 100 ? 99 : 100);
  return { algorithms: 100 - ai, ai };
}

// Zone 8: each archive delivered, once, the most recent first, as the journal lists its entries.
export function deliveries(entries: DecisionEntry[]): Delivery[] {
  const seen = new Set<string>();
  const delivered: Delivery[] = [];
  for (const { delivery } of entries) {
    if (delivery && !seen.has(delivery.archiveName)) {
      seen.add(delivery.archiveName);
      delivered.push(delivery);
    }
  }
  return delivered;
}

export function forgeOf(address: string): string {
  try {
    const host = new URL(address).hostname;
    if (host.includes('github')) {
      return 'github';
    }
    return host === 'dev.azure.com' || host.endsWith('.visualstudio.com') ? 'azure-devops' : host;
  } catch {
    return '';
  }
}

export type PullRequest = {
  address: string;
  number: string;
  forge: string;
  kind: string;
  file: string;
  openedAt: string | undefined;
  merged: boolean;
};

const linked = (address: string | undefined): address is string => /^https:\/\//.test(address ?? '');

// The digits ending an address, with or without a closing slash.
function trailingNumber(address: string): string {
  const trimmed = address.endsWith('/') ? address.slice(0, -1) : address;
  let start = trimmed.length;
  while (start > 0 && trimmed.charAt(start - 1) >= '0' && trimmed.charAt(start - 1) <= '9') start -= 1;
  return trimmed.slice(start);
}

function delivered(address: string, openedAt: string | undefined, kind: string, file: string): Omit<PullRequest, 'merged'> {
  return { address, number: trailingNumber(address), forge: forgeOf(address), kind, file, openedAt };
}

// Zone 8: each pull request Foundry delivered, once, the most recent first: the pull requests a person opened for a
// proposal, as the decision journal keeps them (E1.5, E1.13), and those opened to correct or update a contract, as
// the contract changes journal keeps them (E1.13). A proposal's pull request is merged once the journal holds the
// team rule's merge of that address (E4.3), whose reason starts with the address. Only an https address is linked.
export function pullRequests(entries: DecisionEntry[], changes: ContractChange[] = []): PullRequest[] {
  const merged = new Set(
    entries.filter(entry => entry.decision === 'automatically_merged').map(entry => (entry.reason ?? '').split(' · ')[0])
  );
  const seen = new Set<string>();
  const proposals = entries
    .filter(entry => entry.decision === 'pull_request_opened' && linked(entry.reason))
    .map(entry => delivered(entry.reason as string, entry.decidedAt, 'examples', ''));
  const contracts = changes
    .filter(change => linked(change.address))
    .map(change => delivered(change.address, change.openedAt, change.change, change.file));
  return [...proposals, ...contracts]
    .sort((first, second) => String(second.openedAt ?? '').localeCompare(String(first.openedAt ?? '')))
    .filter(pullRequest => !seen.has(pullRequest.address) && seen.add(pullRequest.address))
    .map(pullRequest => ({ ...pullRequest, merged: merged.has(pullRequest.address) }));
}

// Zone 9: the latest decisions of the journal, the most recent first.
export function latestEntries<T>(entries: T[], count = 4): T[] {
  return entries.slice(0, count);
}

// Zone 9: the journal of the team, its decisions on proposals and those on its APIs for the partner companies,
// openings, closings (FR-601) and masks (FR-602), the most recent first. Both lists come the most recent first: they are merged, a decision on a
// proposal whose instant is unknown keeping its place.
export type JournalEntry = { kind: 'decision'; entry: DecisionEntry } | { kind: 'partner'; decision: PartnerEntry };
export type PartnerEntry = TeamPartnerDecision | PartnerMaskDecision | TeamRecetteDecision;

// The three lists Foundry answers as one, the most recent first; an opening before a mask, then a recette address, of the same
// instant. A list Foundry does not answer, as a version before the masks, leaves the others.
export function partnerEntries(answer: Partial<TeamPartnerDecisions>): PartnerEntry[] {
  return [...(answer.decisions ?? []), ...(answer.masks ?? []), ...(answer.recettes ?? [])].sort((one, other) => Date.parse(other.at) - Date.parse(one.at));
}

export function teamJournal(entries: DecisionEntry[], partners: PartnerEntry[]): JournalEntry[] {
  const journal: JournalEntry[] = [];
  let pending = partners;
  for (const entry of entries) {
    const decidedAt = Date.parse(entry.decidedAt ?? '');
    const notLater = pending.findIndex(decision => !(Date.parse(decision.at) > decidedAt));
    const later = notLater < 0 ? pending : pending.slice(0, notLater);
    journal.push(...later.map(decision => ({ kind: 'partner' as const, decision })), { kind: 'decision', entry });
    pending = pending.slice(later.length);
  }
  return [...journal, ...pending.map(decision => ({ kind: 'partner' as const, decision }))];
}

// Zone 9: how many examples the team's rule accepted on its own (E4.3), as the journal keeps them.
export function automaticallyAccepted(entries: DecisionEntry[]): number {
  return entries.filter(entry => entry.decision === 'automatically_accepted').length;
}

// Zone 9: how many pull requests the team's rule merged on its own (E4.3): its journal keeps one entry per item of
// each, so each proposal counts once.
export function automaticallyMerged(entries: DecisionEntry[]): number {
  return new Set(entries.filter(entry => entry.decision === 'automatically_merged').map(entry => entry.proposalId)).size;
}

// Zone 9: the entries the team's rule wrote, not a person (E4.3).
const TEAM_RULE_ENTRIES = ['automatically_accepted', 'automatically_merged', 'automatic_merge_stopped'];

export function byTeamRule(entry: Pick<DecisionEntry, 'decision'>): boolean {
  return TEAM_RULE_ENTRIES.includes(entry.decision);
}

// The time of a decision as the review shows it: hours and minutes on a 24-hour clock, in the person's time zone.
export function clockTime(instant: string | undefined, language: string): string {
  if (!instant) {
    return '';
  }
  return new Date(instant).toLocaleTimeString(language, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
}

// Zone 1: how many divergences wait for a person to judge them (E2.6, E2.13); null while the follow-ups are unread or
// list none.
export function divergencesToJudge(followUps: Partial<Pick<DivergenceFollowUps, 'followUps'>> | null): number | null {
  return followUps?.followUps ? followUps.followUps.filter(followUp => followUp.awaitsDecision).length : null;
}

// The day a pull request opened, as the delivered examples journal shows it: YYYY-MM-DD in UTC; none when unreadable.
function dayOf(instant: string): string {
  const time = new Date(instant);
  return Number.isNaN(time.getTime()) ? '' : time.toISOString().slice(0, 10);
}

// The hour of an instant, HH:mm in UTC; none when unreadable.
function hourOf(instant: string): string {
  const time = new Date(instant);
  return Number.isNaN(time.getTime()) ? '' : time.toISOString().slice(11, 16);
}

// One part of what Microcks holds of an example, as a label of ui.deliveredExamples.microcks and its arguments.
export type MicrocksPart = { label: 'imported' | 'notImported' | 'neverTested' | 'passed' | 'failed' | 'laterVersion'; args: string[] };

// What Microcks holds of a delivered example (FR-104): « imported · last test passed on <day> at <hour> », « imported,
// never tested », « not yet imported » or « delivered for v<version>, not yet imported in v<later> »; nothing before the
// first reading, nor for a state this page does not know.
export function microcksParts(version: string, microcks: ExampleInMicrocks | null | undefined): MicrocksPart[] {
  if (!microcks) return [];
  if (microcks.import === 'not-imported') return [{ label: 'notImported', args: [] }];
  if (microcks.import === 'not-yet-in-later-version') return [{ label: 'laterVersion', args: [version, microcks.laterVersion ?? ''] }];
  if (microcks.import !== 'imported') return [];
  if (!microcks.lastTest) return [{ label: 'neverTested', args: [] }];
  return [{ label: 'imported', args: [] }, { label: microcks.lastTest.outcome, args: [dayOf(microcks.lastTest.at), hourOf(microcks.lastTest.at)] }];
}

export type DeliveredExampleRow = Omit<DeliveredExample, 'openedAt' | 'microcks'> & {
  key: string;
  openedOn: string;
  linked: boolean;
  microcks: MicrocksPart[];
};

// The delivered examples journal of the team space (FR-104): each entry as the resource gives it and in its order (the
// most recent opening first), with the day its pull request opened and what Microcks holds of it; only an https pull
// request is linked.
export function deliveredExampleRows(entries: DeliveredExample[]): DeliveredExampleRow[] {
  return entries.map(({ openedAt, microcks, ...entry }) => ({
    ...entry,
    key: `${entry.pullRequest.address} ${entry.operation} ${entry.example}`,
    openedOn: dayOf(openedAt),
    linked: linked(entry.pullRequest.address),
    microcks: microcksParts(entry.version, microcks)
  }));
}

// The last reading of Microcks for the delivered examples (NFR-03): its day, and whether it is stale; none before the
// first reading.
export type MicrocksReading = { readOn: string; stale: boolean } | null;

export function microcksReading(journal: Pick<DeliveredExamples, 'microcksReadAt' | 'stale'> | null): MicrocksReading {
  return journal?.microcksReadAt ? { readOn: dayOf(journal.microcksReadAt), stale: journal.stale === true } : null;
}

export type OverviewData = {
  entries: DecisionEntry[];
  // The openings, the closings and the masks of the team space's APIs for the partner companies (FR-601, FR-602); none when the
  // resource did not answer.
  partnerDecisions: PartnerEntry[];
  teamRule: boolean;
  mergeRule: boolean;
  changes: ContractChange[];
  delivered: DeliveredExample[];
  // The last reading of Microcks for the delivered examples (FR-104, NFR-03); null before the first one.
  reading: MicrocksReading;
  // The proposed contracts of the team space (FR-107); null when the resource did not answer.
  proposed: ProposedContractEntry[] | null;
  contracts: number | null;
  open: OpenProposals | null;
  traffic: TrafficCoverage | null;
  followUps: DivergenceFollowUps | null;
  // The notices to the consumers of the team space (FR-303); null when the resource did not answer.
  notices: ConsumerNotice[] | null;
};

// The resources the overview reads, asked together. A resource that does not answer leaves its zone in its empty
// state, never an invented figure.
export async function loadOverview(api: OverviewGateway): Promise<OverviewData> {
  const [decisions, partners, changes, delivered, proposed, apis, open, traffic, followUps, notices] = await Promise.all([
    api.decisions().catch(() => null),
    api.partnerDecisions().catch(() => null),
    api.contractChanges().catch(() => null),
    api.deliveredExamples().catch(() => null),
    api.proposedContracts().catch(() => null),
    api.microcksApis().catch(() => null),
    api.openProposals().catch(() => null),
    api.trafficCoverage().catch(() => null),
    api.divergenceFollowUps().catch(() => null),
    api.consumerNotices().catch(() => null)
  ]);
  return {
    entries: decisions?.entries ?? [],
    partnerDecisions: partners ? partnerEntries(partners) : [],
    teamRule: decisions?.automaticAcceptance === true,
    mergeRule: decisions?.automaticMerge === true,
    changes: changes?.changes ?? [],
    delivered: delivered?.entries ?? [],
    reading: microcksReading(delivered),
    proposed: proposed?.contracts ?? null,
    contracts: Array.isArray(apis) ? apis.length : null,
    open,
    traffic,
    followUps,
    notices: notices?.notices ?? null
  };
}

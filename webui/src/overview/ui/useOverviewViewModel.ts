import { useEffect, useEffectEvent, useState } from 'react';
import type { OverviewGateway } from '../application/OverviewGateway';
import type { ProposalCoverage, ProposedContract } from '../../shared/kernel/foundry';
import { share as fillOf, techniqueRows, transitionRow } from '../application/coverage';
import { labelOf, refusalOf, refusalText, techniqueLabel, type Labels, type Refusal } from '../../shared/kernel/labels';
import {
  automaticallyAccepted,
  automaticallyMerged,
  byTeamRule,
  clockTime,
  deliveredExampleRows,
  deliveries,
  latestEntries,
  loadOverview,
  pullRequests,
  teamJournal,
  type OverviewData,
  type PartnerEntry
} from '../application/overview';
import { dayAndTime } from '../../shared/kernel/written';
import { maskText } from '../../shared/kernel/partnerMasks';
import { forgeName } from '../../shared/application/forge';
import { decidable, fieldText, operationCount, proposedOn, stateText, withDecided } from '../application/proposedContracts';
import { inReview, withDecidedEvolution } from '../application/contractEvolutions';
import { consumerNoticeLines } from '../application/consumerNotices';
import { waitingOf, type WaitingAction, type WaitingFindings } from '../application/waiting';
import { useContractEvolutions, type ContractEvolutionsZone, type SentEvolutionsZone } from './useContractEvolutions/useContractEvolutions';

export type PullRequestRow = {
  address: string;
  forge: string;
  number: string;
  kind: string;
  file: string;
  status: string;
};

// The delivered examples journal (FR-104): one line per example, « API · version · operation · example · technique ·
// provenance · reviewer · day », then its pull request, its state and, once merged, « delivered ».
export type DeliveredExampleLine = {
  key: string;
  entry: string;
  // No link to a pull request outside https.
  pullRequest: { text: string; href: string | null };
  state: string;
  delivered: string | null;
  // What Microcks holds of the example (FR-104); null before the first reading.
  microcks: string | null;
};

// The zone, with the day of the last reading of Microcks and « stale » beyond the threshold (NFR-03); null before the
// first reading.
export type DeliveredExamplesZone = { rows: DeliveredExampleLine[]; empty: string | null; reading: string | null; stale: string | null };

// A proposed contract as the person reads it (FR-107): « payment-webhooks · proposed on 2026-12-09 at 10:00 · 3 operations »,
// its state, Read, which unfolds its operations, their fields and the document, and, while pending, Accept and Reject.
export type ProposedContractAction = { id: string; text: string; disabled: boolean; run: () => void };

export type ProposedContractReading = {
  operations: { key: string; title: string; fields: string[] }[];
  documentTitle: string;
  document: string;
};

export type ProposedContractLine = {
  key: string;
  flow: string;
  proposed: string;
  operations: string;
  state: string;
  decided: boolean;
  read: { text: string; expanded: boolean; run: () => void };
  decisions: ProposedContractAction[];
  // The contract whole, once Read unfolded it and Foundry answered.
  reading: ProposedContractReading | null;
};

export type ProposedContractsZone = { intro: string; rows: ProposedContractLine[]; unavailable: string | null; refusal: string | null };

// The notices to the consumers of the team space (FR-303): one dated line per notice and, when the page can open it, the
// link to the « Changements » page of the API.
export type ConsumerNoticeRow = { key: string; text: string; changes: { text: string; run: () => void } | null };

export type ConsumerNoticesZone = { intro: string; rows: ConsumerNoticeRow[]; unavailable: string | null };

// A decision of the journal; `day`, the day it was taken (YYYY-MM-DD), when `when` writes that day alone.
export type LogRow = { key: number; who: string; what: string; when: string; day?: string };

// Zone 7: one bar, as the name, the figure and the width of its fill.
export type Bar = { code: string; name: string; figure: string; width: string };

export type TechniqueCoverage = {
  bars: Bar[];
  transitions: Bar & { missing: string[] };
  gherkin: Bar;
};

export type OperationRow = { operation: string; techniques: string[]; errorCase: boolean };

export type OperationCoverage = { summary: string; rows: OperationRow[] };

export type RuleLine = { title: string; summary: string; state: string };

// What waits for the team: a sentence, the levels of the findings, one main action at most, the types of findings, each
// opening « Quality » on it, and what else waits.
export type WaitingView = {
  title: string;
  levels: string;
  action: { text: string; run: () => void } | null;
  types: { key: string; name: string; count: number; open: () => void }[];
  notes: string[];
};

// Everything the view shows, ready to write: the view holds no logic.
export type OverviewViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // « What is waiting for payments-team ».
  subtitle: string;
  waiting: WaitingView;
  pullRequests: PullRequestRow[];
  archives: { name: string; href: string }[];
  noDelivery: boolean;
  deliveredExamples: DeliveredExamplesZone;
  // Null while there is nothing to say of them.
  proposedContracts: ProposedContractsZone | null;
  contractEvolutions: ContractEvolutionsZone | null;
  sentEvolutions: SentEvolutionsZone | null;
  consumerNotices: ConsumerNoticesZone | null;
  log: LogRow[];
  teamRule: RuleLine;
  mergeRule: RuleLine;
  // The coverage of the proposal open in the page; null without any.
  operationCoverage: OperationCoverage | null;
  techniqueCoverage: TechniqueCoverage | null;
};

// What an entry of the partners' portal, or of the recette address of an API, says of its author.
function decidedText(label: (key: string, ...parameters: unknown[]) => string, decision: PartnerEntry): string {
  if ('mask' in decision) {
    return label(`ui.overview.log.partner_${decision.kind}`, maskText(label, decision.mask), decision.api);
  }
  return 'companyName' in decision
    ? label(`ui.overview.log.partner_${decision.kind}`, decision.api, decision.companyName)
    : label(`ui.overview.log.recette_${decision.kind}`, decision.api);
}

const NOTHING_READ: OverviewData = {
  entries: [], partnerDecisions: [], teamRule: false, mergeRule: false, changes: [], delivered: [], reading: null, proposed: [], evolutions: [], sent: [], open: null,
  notices: []
};

// The words of the one main action; each opens « Quality ».
const ACTIONS: Record<WaitingAction, string> = {
  findings: 'ui.overview.findings.see', quality: 'ui.overview.findings.quality', audit: 'ui.overview.audit'
};

export type OverviewViewModelInput = {
  api: OverviewGateway;
  labels: Labels;
  language: string;
  // The proposal open in the page (« ?proposal=<id> »): the coverage belongs to it.
  proposalId?: string | undefined;
  onRefusal?: ((refusal: Refusal | null) => void) | undefined;
  // The findings to handle on the contracts of the team, which the app counts for its menu too.
  findings: WaitingFindings;
  // The team space, as it is written; undefined until read.
  teamSpace?: string | undefined;
  // Opens « Quality », filtered on a type of finding, or on every one.
  onQuality: (type: string | null) => void;
  // Opens the « Changements » page of an API, from a notice to the consumers (FR-303).
  onChanges?: ((name: string) => void) | undefined;
};

// The ViewModel of the Overview: reads the resources through the use case, then shapes what the view writes.
export function useOverviewViewModel({ api, labels, language, proposalId, findings, teamSpace, onRefusal, onQuality, onChanges }: OverviewViewModelInput): OverviewViewModel {
  const [data, setData] = useState<OverviewData>(NOTHING_READ);
  const [coverage, setCoverage] = useState<ProposalCoverage | null>(null);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal?.(refusal));
  // The proposed contract Read unfolded, whole once Foundry answered; the one a decision waits for; what Foundry refused.
  const [reading, setReading] = useState<{ id: string; contract: ProposedContract | null } | null>(null);
  const [deciding, setDeciding] = useState<string | null>(null);
  const [proposalRefusal, setProposalRefusal] = useState<Refusal | null>(null);

  useEffect(() => {
    let current = true;
    setCoverage(null);
    reportRefusal(null);
    if (proposalId) {
      api.proposalCoverage(proposalId).then(
        answer => {
          if (current) {
            setCoverage(answer);
          }
        },
        (error: unknown) => {
          if (current) {
            reportRefusal(refusalOf(error));
          }
        }
      );
    }
    return () => {
      current = false;
    };
  }, [api, proposalId]);

  useEffect(() => {
    let current = true;
    void loadOverview(api).then(read => {
      if (current) {
        setData(read);
      }
    });
    return () => {
      current = false;
    };
  }, [api]);

  // After a decision, the list and the journal are read again: the journal shows the new entry. A resource that does not
  // answer keeps what the zone shows.
  const reloadAfterDecision = () =>
    Promise.all([api.proposedContracts().catch(() => null), api.decisions().catch(() => null)]).then(([proposed, decisions]) =>
      setData(current => ({
        ...current,
        proposed: proposed?.contracts ?? current.proposed,
        ...(decisions
          ? { entries: decisions.entries, teamRule: decisions.automaticAcceptance === true, mergeRule: decisions.automaticMerge === true }
          : {})
      }))
    );

  const readContract = (id: string) => {
    if (reading?.id === id) {
      setReading(null);
      return;
    }
    setReading({ id, contract: null });
    setProposalRefusal(null);
    api.proposedContract(id).then(
      contract => setReading(current => (current?.id === id ? { id, contract } : current)),
      (error: unknown) => {
        setProposalRefusal(refusalOf(error));
        setReading(current => (current?.id === id ? null : current));
      }
    );
  };

  // The refresh rule: the answer of the command replaces the contract's row, then the list and the journal are read
  // again; a refused decision (already decided, unknown) shows its message, and the list is read again too.
  const decideContract = (id: string, command: () => Promise<ProposedContract>) => {
    setDeciding(id);
    setProposalRefusal(null);
    command()
      .then(
        decided => {
          setData(current => ({ ...current, proposed: withDecided(current.proposed ?? [], decided) }));
          setReading(current => (current?.id === id ? { id, contract: decided } : current));
        },
        (error: unknown) => setProposalRefusal(refusalOf(error))
      )
      .finally(() => {
        setDeciding(null);
        void reloadAfterDecision();
      });
  };

  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  // After a decision on a change an agent proposes, its pull request shows among the deliveries; a refusal may come from a decision of someone else.
  const { contractEvolutions, sentEvolutions } = useContractEvolutions({
    api, label, labels, evolutions: data.evolutions, sent: data.sent,
    onDecided: decided => setData(current => ({ ...current, evolutions: withDecidedEvolution(current.evolutions ?? [], decided) })),
    onSettled: () => void Promise.all([
      api.contractEvolutions().catch(() => null), api.sentEvolutions().catch(() => null), api.contractChanges().catch(() => null)
    ]).then(([evolutions, sent, changes]) => setData(current => ({
      ...current,
      evolutions: evolutions?.evolutions ?? current.evolutions,
      sent: sent?.evolutions ?? current.sent,
      changes: changes?.changes ?? current.changes
    })))
  });
  const opened = pullRequests(data.entries, data.changes);
  const archives = deliveries(data.entries).map(delivery => ({ name: delivery.archiveName, href: api.url(delivery.href) }));
  const rule = (summaryKey: string, count: number, on: boolean, onKey: string, offKey: string): RuleLine => ({
    title: label('ui.overview.log.teamRule'),
    summary: label(summaryKey, count),
    state: label(on ? onKey : offKey)
  });

  const bar = (code: string, name: string, figure: string, covered: number, total: number): Bar => ({
    code, name, figure, width: `${fillOf(covered, total) * 100}%`
  });
  const transitions = transitionRow(coverage);
  // A code the page has no label for is shown as it is.
  const named = (prefix: string, code: string) => labels[`${prefix}.${code}`] ?? code;
  const delivered: DeliveredExampleLine[] = deliveredExampleRows(data.delivered).map(row => ({
    key: row.key,
    entry: [row.api, row.version, row.operation, row.example, named('ui.deliveredExamples.technique', row.technique),
      label('ui.deliveredExamples.provenance',
        row.origins.length > 0 ? row.origins.map(origin => named('ui.deliveredExamples.origin', origin)).join(', ') : '—'),
      row.reviewedBy === null ? label('ui.deliveredExamples.notReviewed') : label('ui.deliveredExamples.reviewedBy', row.reviewedBy),
      row.openedOn].filter(part => part !== '').join(' · '),
    pullRequest: { text: label('ui.deliveredExamples.pullRequest', row.pullRequest.number), href: row.linked ? row.pullRequest.address : null },
    state: label(`ui.deliveredExamples.state.${row.state}`),
    delivered: row.delivered ? label('ui.deliveredExamples.delivered') : null,
    microcks: row.microcks.length > 0
      ? row.microcks.map(part => label(`ui.deliveredExamples.microcks.${part.label}`, ...part.args)).join(' · ')
      : null
  }));

  const readingOf = (contract: ProposedContract): ProposedContractReading => ({
    operations: contract.operations.map(operation => ({
      key: `${operation.method} ${operation.path}`,
      title: `${operation.method} ${operation.path} · ${label(operation.calls === 1 ? 'ui.trafficContract.calls.one' : 'ui.trafficContract.calls.many', operation.calls)}`,
      fields: operation.fields.length > 0
        ? operation.fields.map(field => fieldText(label, field))
        : [label('ui.overview.proposedContracts.noField')]
    })),
    documentTitle: label('ui.overview.proposedContracts.document'),
    document: contract.document
  });
  const proposedRows: ProposedContractLine[] = (data.proposed ?? []).map(entry => {
    const expanded = reading?.id === entry.id;
    return {
      key: entry.id,
      flow: entry.flow,
      proposed: proposedOn(label, entry),
      operations: operationCount(label, entry.operations),
      state: stateText(label, entry),
      decided: !decidable(entry),
      read: {
        text: label(expanded ? 'ui.overview.proposedContracts.close' : 'ui.overview.proposedContracts.read'),
        expanded,
        run: () => readContract(entry.id)
      },
      decisions: decidable(entry)
        ? [
            { id: 'accept', text: label('ui.overview.proposedContracts.accept'), disabled: deciding !== null,
              run: () => decideContract(entry.id, () => api.acceptProposedContract(entry.id)) },
            { id: 'reject', text: label('ui.overview.proposedContracts.reject'), disabled: deciding !== null,
              run: () => decideContract(entry.id, () => api.rejectProposedContract(entry.id)) }
          ]
        : [],
      reading: expanded && reading.contract ? readingOf(reading.contract) : null
    };
  });

  const notices: ConsumerNoticeRow[] = consumerNoticeLines(labels, data.notices ?? []).map(line => ({
    key: line.key,
    text: line.text,
    changes: onChanges ? { text: label('ui.overview.consumerNotices.changes'), run: () => onChanges(line.api) } : null
  }));

  const { title, action, notes } = waitingOf(label, findings, data === NOTHING_READ ? undefined : {
    examples: data.open, contracts: data.proposed?.filter(decidable).length ?? null, evolutions: data.evolutions?.filter(inReview).length ?? null
  });

  return {
    label,
    subtitle: teamSpace ? label('ui.overview.subtitle', teamSpace) : label('ui.overview.subtitle.team'),
    waiting: {
      title,
      levels: findings.levels,
      action: action && { text: label(ACTIONS[action]), run: () => onQuality(null) },
      types: findings.types.map(({ type, name, count }) => ({ key: type, name, count, open: () => onQuality(type) })),
      notes
    },
    operationCoverage: coverage
      ? {
          summary: label('ui.coverage.summary', coverage.withNominal, coverage.operationCount, coverage.withError),
          rows: coverage.operations.map(operation => ({
            ...operation,
            techniques: operation.techniques.map(technique => techniqueLabel(labels, technique))
          }))
        }
      : null,
    techniqueCoverage: coverage
      ? {
          bars: techniqueRows(coverage).map(row =>
            bar(row.technique, techniqueLabel(labels, row.technique), label('ui.coverage.figure', row.covered, row.total), row.covered, row.total)
          ),
          transitions: {
            ...bar('transitions', label('ui.coverage.stateTransitions'),
              label('ui.coverage.transitionFigure', transitions.covered, transitions.possible),
              transitions.covered, transitions.possible),
            missing: transitions.missing.map(missing => label('ui.coverage.missingTransition', missing.field, missing.from, missing.to))
          },
          gherkin: bar('gherkin', label('ui.coverage.gherkin'),
            label('ui.coverage.scenarioFigure', coverage.scenarios.traced, coverage.scenarios.total),
            coverage.scenarios.traced, coverage.scenarios.total)
        }
      : null,
    pullRequests: opened.map(pullRequest => ({
      address: pullRequest.address,
      forge: forgeName(pullRequest.forge),
      number: pullRequest.number,
      kind: label(`ui.overview.deliveries.kind.${pullRequest.kind}`),
      file: pullRequest.file,
      status: pullRequest.merged ? `✓ ${label('ui.overview.deliveries.merged')}` : label('ui.overview.deliveries.opened')
    })),
    archives,
    noDelivery: opened.length === 0 && archives.length === 0,
    deliveredExamples: {
      rows: delivered,
      empty: delivered.length === 0 ? label('ui.deliveredExamples.empty') : null,
      reading: data.reading ? label('ui.deliveredExamples.microcks.readAt', data.reading.readOn) : null,
      stale: data.reading?.stale ? label('ui.deliveredExamples.microcks.stale') : null
    },
    proposedContracts: proposedRows.length === 0 && data.proposed && !proposalRefusal ? null : {
      intro: label('ui.overview.proposedContracts.intro'),
      rows: proposedRows,
      unavailable: data.proposed ? null : label('ui.overview.proposedContracts.unavailable'),
      refusal: proposalRefusal ? refusalText(labels, proposalRefusal) : null
    },
    contractEvolutions,
    sentEvolutions,
    consumerNotices: notices.length === 0 && data.notices ? null : {
      intro: label('ui.overview.consumerNotices.intro'),
      rows: notices,
      unavailable: data.notices ? null : label('ui.overview.consumerNotices.unavailable')
    },
    log: latestEntries(teamJournal(data.entries, data.partnerDecisions)).map((line, key) =>
      line.kind === 'partner'
        ? {
            key,
            who: line.decision.by,
            what: decidedText(label, line.decision),
            when: dayAndTime(line.decision.at)?.[0] ?? line.decision.at,
            day: dayAndTime(line.decision.at)?.[0]
          }
        : {
            key,
            who: byTeamRule(line.entry) ? label('ui.overview.log.teamRule') : (line.entry.reviewer ?? ''),
            what: label(`ui.overview.log.${line.entry.decision}`, line.entry.itemName),
            when: `${line.entry.operation ?? ''} · ${clockTime(line.entry.decidedAt, language)}`
          }
    ),
    teamRule: rule('ui.overview.log.teamRuleSummary', automaticallyAccepted(data.entries), data.teamRule,
      'ui.overview.log.teamRuleOn', 'ui.overview.log.teamRuleOff'),
    mergeRule: rule('ui.overview.log.mergeRuleSummary', automaticallyMerged(data.entries), data.mergeRule,
      'ui.overview.log.mergeRuleOn', 'ui.overview.log.mergeRuleOff')
  };
}

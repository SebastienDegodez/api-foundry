import { useEffect, useRef, useState } from 'react';
import { FoundryRefusal, type FoundryApi, type ProposalCoverage } from '../../ports/FoundryApi';
import { findingText, impactText, omittedLines, shownRows } from '../../usecases/contractCoverage';
import { share as fillOf, techniqueRows, transitionRow } from '../../usecases/coverage';
import { labelOf, techniqueLabel, type Labels, type Refusal } from '../../usecases/labels';
import {
  automaticallyAccepted,
  automaticallyMerged,
  builtBy,
  byTeamRule,
  clockTime,
  deliveries,
  forgeName,
  latestEntries,
  loadOverview,
  pullRequests,
  type OverviewData
} from '../../usecases/overview';

export type PullRequestRow = {
  address: string;
  forge: string;
  number: string;
  kind: string;
  file: string;
  status: string;
};

export type LogRow = { key: number; who: string; what: string; when: string };

// Zone 6, « Contract vs traffic »: the findings of the contracts some call counted for.
export type TrafficRow = {
  key: string;
  kind: string;
  api: string;
  operationParts: string[];
  finding: string;
  impact: string;
  quiet: boolean;
};

export type ContractTraffic = { rows: TrafficRow[]; more: string | null; omitted: { key: string; text: string }[]; empty: string | null };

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

// Everything the view shows, ready to write: the view holds no logic.
export type OverviewViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  pending: number;
  contractsFigure: string;
  contractsHint: string;
  builtByFigure: string;
  builtByHint: string;
  pullRequests: PullRequestRow[];
  archives: { name: string; href: string }[];
  noDelivery: boolean;
  log: LogRow[];
  teamRule: RuleLine;
  mergeRule: RuleLine;
  contractTraffic: ContractTraffic | null;
  operationCoverage: OperationCoverage | null;
  techniqueCoverage: TechniqueCoverage | null;
  noCoverage: string;
};

const NOTHING_READ: OverviewData = {
  entries: [], teamRule: false, mergeRule: false, changes: [], contracts: null, open: null, traffic: null
};

export type OverviewViewModelInput = {
  api: FoundryApi;
  labels: Labels;
  language: string;
  // The proposal open in the page (« ?proposal=<id> »): the coverage belongs to it.
  proposalId?: string | undefined;
  onRefusal?: ((refusal: Refusal | null) => void) | undefined;
};

// The ViewModel of the Overview: reads the resources through the use case, then shapes what the view writes.
// The traffic listener and divergences cards (zones 2 and 4) stay in their empty state, as in the Svelte front.
export function useOverviewViewModel({ api, labels, language, proposalId, onRefusal }: OverviewViewModelInput): OverviewViewModel {
  const [data, setData] = useState<OverviewData>(NOTHING_READ);
  const [coverage, setCoverage] = useState<ProposalCoverage | null>(null);
  const refusal = useRef(onRefusal);
  refusal.current = onRefusal;

  useEffect(() => {
    let current = true;
    setCoverage(null);
    refusal.current?.(null);
    if (proposalId) {
      api.proposalCoverage(proposalId).then(
        answer => {
          if (current) {
            setCoverage(answer);
          }
        },
        (error: unknown) => {
          if (current) {
            refusal.current?.(
              error instanceof FoundryRefusal
                ? { message: error.message, reason: error.reason, parameters: error.parameters }
                : { message: error instanceof Error ? error.message : String(error) }
            );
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

  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  const share = builtBy(data.open);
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
  const traffic = data.traffic;
  const shown = traffic ? shownRows(traffic, true) : null;
  const omitted = traffic ? omittedLines(label, traffic, true) : [];
  const transitions = transitionRow(coverage);

  return {
    label,
    contractTraffic:
      traffic && shown
        ? {
            rows: shown.rows.map(row => ({
              key: `${row.kind} ${row.api} ${row.operation} ${'name' in row ? row.name : ''}`,
              kind: row.kind,
              api: row.api,
              operationParts: row.operation.split('/'),
              finding: findingText(label, row, traffic),
              impact: impactText(label, row),
              quiet: row.kind === 'unobserved' || row.kind === 'silent'
            })),
            more: shown.more > 0 ? label('ui.coverage.traffic.more', shown.more) : null,
            omitted,
            empty: shown.rows.length === 0 && omitted.length === 0 ? label('ui.overview.contractVsTraffic.none') : null
          }
        : null,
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
    noCoverage:
      !proposalId && data.open?.openProposals
        ? label('ui.overview.coverage.elsewhere', data.open.openProposals)
        : label('ui.coverage.empty'),
    pending: data.open?.pendingItems ?? 0,
    contractsFigure: data.contracts === null ? '—' : String(data.contracts),
    contractsHint:
      data.contracts === null ? label('ui.microcks.unavailable') : label('ui.overview.contracts.microcks', data.contracts),
    builtByFigure: share ? `${share.algorithms}%` : '—',
    builtByHint: share ? label('ui.overview.builtBy.share', share.ai) : label('ui.overview.builtBy.none'),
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
    log: latestEntries(data.entries).map((entry, key) => ({
      key,
      who: byTeamRule(entry) ? label('ui.overview.log.teamRule') : (entry.reviewer ?? ''),
      what: label(`ui.overview.log.${entry.decision}`, entry.itemName),
      when: `${entry.operation ?? ''} · ${clockTime(entry.decidedAt, language)}`
    })),
    teamRule: rule('ui.overview.log.teamRuleSummary', automaticallyAccepted(data.entries), data.teamRule,
      'ui.overview.log.teamRuleOn', 'ui.overview.log.teamRuleOff'),
    mergeRule: rule('ui.overview.log.mergeRuleSummary', automaticallyMerged(data.entries), data.mergeRule,
      'ui.overview.log.mergeRuleOn', 'ui.overview.log.mergeRuleOff')
  };
}

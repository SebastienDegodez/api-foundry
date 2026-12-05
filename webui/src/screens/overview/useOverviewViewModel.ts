import { useEffect, useState } from 'react';
import type { FoundryApi } from '../../ports/FoundryApi';
import { labelOf, type Labels } from '../../usecases/labels';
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
};

const NOTHING_READ: OverviewData = {
  entries: [], teamRule: false, mergeRule: false, changes: [], contracts: null, open: null
};

export type OverviewViewModelInput = { api: FoundryApi; labels: Labels; language: string };

// The ViewModel of the Overview: reads the resources through the use case, then shapes what the view writes.
// TODO(story overview, zones 6 and 7): the coverage by operation and by technique (Coverage.svelte and
// OperationCoverage.svelte of the Svelte front), and the traffic and divergences zones, are not ported yet.
export function useOverviewViewModel({ api, labels, language }: OverviewViewModelInput): OverviewViewModel {
  const [data, setData] = useState<OverviewData>(NOTHING_READ);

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

  return {
    label,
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

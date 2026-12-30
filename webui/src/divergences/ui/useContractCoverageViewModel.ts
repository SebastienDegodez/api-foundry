// The ViewModel of the coverage of each contract by its traffic (PRD §19, Contract vs traffic, zone 3; E2.18), full: what
// the contracts do not document, with its calls, and what nobody called over the window, never reported (E2.10). Each
// undocumented operation can « propose the addition »: the path item to add is shown, Foundry writes nothing. Read only,
// from GET /api/traffic/coverage. The snippet shown is the one of the row opened; a row that is no more in the coverage
// closes it.
import { useCallback, useState } from 'react';
import type { TrafficCoverage } from '../../shared/kernel/foundry';
import { additionSnippet, findingText, impactText, omittedLines, shownRows } from '../../shared/application/contractCoverage';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import { useFocus, type FocusNode } from '../../shared/useFocus/useFocus';

export type ContractCoverageViewModelInput = { labels: Labels; coverage: TrafficCoverage | null };

export type ContractCoverageViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  rows: {
    key: string;
    kind: string;
    api: string;
    operationParts: string[];
    finding: string;
    impact: { quiet: boolean; text: string };
    status: string;
    propose: { expanded: boolean; ariaLabel: string; text: string; run: () => void } | null;
    addition: { snippet: string; hint: string; node: FocusNode } | null;
  }[];
  more: string | null;
  omitted: { key: string; text: string }[];
  empty: string | null;
};

export const useContractCoverageViewModel = ({ labels, coverage }: ContractCoverageViewModelInput): ContractCoverageViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [proposed, setProposed] = useState<string | null>(null);
  const { nodeOf, focusOn } = useFocus();

  const shown = shownRows(coverage, false);
  const omitted = omittedLines(label, coverage, false);
  return {
    label,
    rows: shown.rows.map(row => {
      const key = `${row.kind} ${row.api} ${row.operation} ${'name' in row ? row.name : ''}`;
      const rowKey = `${row.api} ${row.operation}`;
      const quiet = row.kind === 'unobserved' || row.kind === 'silent';
      const open = row.kind === 'undocumented' && proposed === rowKey;
      return {
        key,
        kind: row.kind,
        api: row.api,
        operationParts: row.operation.split('/'),
        finding: findingText(label, row, coverage),
        impact: { quiet, text: impactText(label, row) },
        status: quiet ? label('ui.coverage.traffic.noTraffic') : 'status' in row && row.status === 'proposed' ? label('ui.coverage.traffic.toConfirm') : '',
        propose:
          row.kind === 'undocumented'
            ? {
                expanded: open,
                ariaLabel: label('ui.coverage.traffic.proposeOf', row.operation),
                text: label('ui.coverage.traffic.propose'),
                run: () => {
                  const next = proposed === rowKey ? null : rowKey;
                  setProposed(next);
                  if (next) {
                    focusOn(`snippet:${next}`);
                  }
                }
              }
            : null,
        addition: row.kind === 'undocumented' && open
          ? { snippet: additionSnippet(row), hint: label('ui.coverage.traffic.additionHint', row.api), node: nodeOf(`snippet:${rowKey}`) }
          : null
      };
    }),
    more: shown.more > 0 ? label('ui.coverage.traffic.more', shown.more) : null,
    omitted,
    empty: coverage && shown.rows.length === 0 && omitted.length === 0 ? label('ui.coverage.traffic.none') : null
  };
};

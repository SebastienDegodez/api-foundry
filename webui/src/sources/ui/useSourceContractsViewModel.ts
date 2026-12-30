// The ViewModel of the contracts zone of the Sources screen (PRD §19, Sources, zone 2; E2.4): each contract of the
// space, its primary source, the only one Foundry proposes to change, its secondary source, only compared, and the
// names that bind observed flows to it with the flows bound. Every source, name and figure comes from the HTTP
// resources. The two reads are dropped when the API changes or the screen ends before they answer.
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import type { ContractSources, TrafficBindings } from '../../shared/kernel/foundry';
import type { SourcesGateway } from '../application/SourcesGateway';
import { sourceText } from '../../shared/kernel/flows';
import { boundFlowText, comparisonText, contractRows, correspondenceText } from '../application/flows';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../shared/kernel/labels';

export type SourceContractsViewModelInput = {
  api: SourcesGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type SourceContractsViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  unreached: { key: string; text: string }[];
  rows: {
    key: string;
    api: string;
    primary: string;
    secondary: { text: string; comparison: string; comparisonText: string } | null;
    correspondences: { key: string; text: string }[];
    flows: { key: string; text: string }[];
    unlisted: string | null;
  }[];
  // True once both reads answered and no contract came back.
  noContract: boolean;
};

export const useSourceContractsViewModel = ({ api, labels, onRefusal }: SourceContractsViewModelInput): SourceContractsViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  // Read only by the effect below.
  const reportRefusal = useEffectEvent((error: unknown) => onRefusal(refusalOf(error)));
  const [read, setRead] = useState<{ sources: ContractSources; bindings: TrafficBindings } | null>(null);

  useEffect(() => {
    let current = true;
    setRead(null);
    Promise.all([api.contractSources(), api.trafficBindings()]).then(
      ([sources, bindings]) => current && setRead({ sources, bindings }),
      (error: unknown) => current && reportRefusal(error)
    );
    return () => {
      current = false;
    };
  }, [api]);

  const rows = contractRows(read?.sources, read?.bindings);
  return {
    label,
    unreached: (read?.sources.unreached ?? []).map(source => ({ key: source, text: label('ui.flows.unreached', source) })),
    rows: rows.map(row => ({
      key: row.primary.key || row.api,
      api: row.api,
      primary: sourceText(row.primary),
      secondary: row.secondary && {
        text: sourceText(row.secondary),
        comparison: row.comparison,
        comparisonText: comparisonText(label, row)
      },
      correspondences: row.correspondences.map(correspondence => ({
        key: `${correspondence.rule} ${correspondence.name}`,
        text: correspondenceText(label, correspondence)
      })),
      flows: row.flows.map(flow => ({ key: `${flow.rule} ${flow.service}`, text: boundFlowText(label, flow) })),
      unlisted: row.flows.length > 0 && row.unlisted > 0 ? label('ui.flows.unlisted', row.unlisted) : null
    })),
    noContract: read !== null && rows.length === 0
  };
};

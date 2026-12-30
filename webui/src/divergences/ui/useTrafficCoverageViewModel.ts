// The ViewModel of « Traffic coverage » (PRD §19, Contract vs traffic), zone by zone: « Run comparison now », which reads
// every zone again since Foundry compares each contract with its traffic when it is read, the coverage of each contract by
// its traffic (E2.18), the counts of the traffic every replica kept, summed, which survive a restart (FR-102, FR-103: names
// and numbers only, « no traffic observed » for an operation nobody called), the secondary source of each contract compared
// with its primary, never changed, and the traffic no contract claims, each flow with its host and the line that would bind
// it (E2.4). Foundry never writes that line itself: the person adds it to her team folder, or sets the label in Microcks.
// Every figure comes from the HTTP resources.
//
// Each zone is read alone: one that fails says so and leaves the others shown. Every answer is dropped when the API changes
// or the screen ends before it comes.
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ContractSources, TrafficBindings, TrafficCounts, TrafficCoverage } from '../../shared/kernel/foundry';
import type { DivergencesGateway } from '../application/DivergencesGateway';
import { windowText } from '../../shared/application/contractCoverage';
import { differingText, mappableApis, mappingSnippet, secondarySources } from '../application/flows';
import { countRows, summedText, type CountRow } from '../application/trafficCounts';
import { sourceText } from '../../shared/kernel/flows';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../shared/kernel/labels';
import { useFocus, type FocusNode } from '../../shared/useFocus/useFocus';

export type TrafficCoverageViewModelInput = {
  api: DivergencesGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // The comparison was asked again: the divergences are read again with the zones.
  onCompare: () => void;
};

export type TrafficCoverageViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Busy until every zone has answered again.
  compare: { text: string; disabled: boolean; run: () => void };
  // The coverage as read (null before it), for the zone that shows it.
  coverage: { data: TrafficCoverage | null; intro: string | null };
  // The counts of each operation, summed from every replica (null intro before they are read).
  counts: { intro: string | null; rows: CountRow[]; none: string | null };
  secondaries: {
    rows: { key: string; api: string; secondary: string; against: string; comparison: { kind: string; text: string } }[];
    none: boolean;
  };
  unmatched: {
    flows: {
      key: string;
      service: string;
      unknownApi: string | null;
      host: string;
      exchanges: number;
      mapping: { expanded: boolean; ariaLabel: string; disabled: boolean; text: string; toggle: () => void };
      panel: {
        label: string;
        value: number;
        options: { key: string; text: string }[];
        choose: (index: number) => void;
        snippet: string;
        snippetNode: FocusNode;
        hint: string;
      } | null;
    }[];
    unlisted: string | null;
    unnamed: string | null;
    none: boolean;
  };
};

export const useTrafficCoverageViewModel = ({ api, labels, onRefusal, onCompare }: TrafficCoverageViewModelInput): TrafficCoverageViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));

  const [sources, setSources] = useState<ContractSources | null>(null);
  const [bindings, setBindings] = useState<TrafficBindings | null>(null);
  const [coverage, setCoverage] = useState<TrafficCoverage | null>(null);
  const [trafficCounts, setTrafficCounts] = useState<TrafficCounts | null>(null);
  const [mapping, setMapping] = useState<string | null>(null);
  const [chosen, setChosen] = useState(0);
  const [round, setRound] = useState(0);
  const [comparing, setComparing] = useState(true);
  const { nodeOf, focusOn } = useFocus();

  // The screen of one API: a change of API, a new comparison, or the end of the screen, drops every answer still coming.
  // A new comparison keeps the zones shown until their new answers replace them.
  const scope = useRef(0);
  const compared = useRef<DivergencesGateway | null>(null);
  useEffect(() => {
    const mine = ++scope.current;
    if (compared.current !== api) {
      compared.current = api;
      setSources(null);
      setBindings(null);
      setCoverage(null);
      setTrafficCounts(null);
      setMapping(null);
      setChosen(0);
    }
    setComparing(true);
    // Each zone loads alone: one that fails says so and leaves the others shown.
    const read = <T,>(ask: () => Promise<T>, keep: (answer: T) => void) =>
      ask().then(
        answer => mine === scope.current && keep(answer),
        (error: unknown) => mine === scope.current && reportRefusal(refusalOf(error))
      );
    void Promise.all([
      read(() => api.contractSources(), setSources),
      read(() => api.trafficBindings(), setBindings),
      read(() => api.trafficCoverage(), setCoverage),
      read(() => api.trafficCounts(), setTrafficCounts)
    ]).then(() => mine === scope.current && setComparing(false));
    return () => {
      if (scope.current === mine) {
        scope.current++;
      }
    };
  }, [api, round]);

  const apis = mappableApis(bindings);
  const secondaries = secondarySources(sources);
  const countsShown = countRows(label, trafficCounts);

  const opened = mapping !== null && apis.length > 0 ? mapping : null;
  const candidate = apis[chosen] ?? apis[0];
  // One service may be listed once per host.
  const flows = (bindings?.unmatched ?? []).map(flow => ({ ...flow, key: JSON.stringify([flow.service, flow.host ?? null]) }));

  return {
    label,
    compare: {
      text: label('ui.divergences.compare'),
      disabled: comparing,
      run: () => {
        if (!comparing) {
          setRound(current => current + 1);
          onCompare();
        }
      }
    },
    coverage: { data: coverage, intro: coverage ? label('ui.coverage.traffic.intro', windowText(label, coverage)) : null },
    counts: {
      intro: countsIntro(label, trafficCounts),
      rows: countsShown,
      none: trafficCounts && countsShown.length === 0 ? label('ui.counts.none') : null
    },
    secondaries: {
      rows: secondaries.map(source => ({
        key: `${source.apiName} ${source.apiVersion}`,
        api: `${source.apiName} ${source.apiVersion}`,
        secondary: sourceText(source.secondary!),
        against: label('ui.divergences.against', sourceText(source.primary)),
        comparison: { kind: source.comparison, text: differingText(label, source) }
      })),
      none: sources !== null && secondaries.length === 0
    },
    unmatched: {
      flows: flows.map(flow => ({
        key: flow.key,
        service: flow.service,
        unknownApi: flow.unknownApi ? label('ui.divergences.unknownApi', flow.unknownApi) : null,
        host: flow.host ?? '—',
        exchanges: flow.exchanges,
        mapping: {
          expanded: opened === flow.key,
          ariaLabel: label('ui.divergences.addMappingOf', flow.service),
          disabled: apis.length === 0,
          text: label('ui.divergences.addMapping'),
          toggle: () => {
            const next = mapping === flow.key ? null : flow.key;
            setMapping(next);
            setChosen(0);
            if (next) {
              focusOn('mapping-snippet');
            }
          }
        },
        panel:
          opened === flow.key && candidate
            ? {
                label: label('ui.divergences.mappingFor', flow.service),
                value: Math.max(apis.indexOf(candidate), 0),
                options: apis.map(each => ({ key: `${each.name} ${each.version}`, text: `${each.name} ${each.version}` })),
                choose: setChosen,
                snippet: mappingSnippet(flow.service, candidate),
                snippetNode: nodeOf('mapping-snippet'),
                hint: label('ui.divergences.mappingHint', flow.service)
              }
            : null
      })),
      unlisted: bindings && bindings.unmatched.length > 0 && bindings.unlisted > 0 ? label('ui.divergences.unlisted', bindings.unlisted) : null,
      unnamed: bindings?.unnamed ? label('ui.divergences.unnamed', bindings.unnamed) : null,
      none: bindings !== null && bindings.unmatched.length === 0 && !bindings.unnamed
    }
  };
};

// What the counts cover and when they were summed; that none was summed yet; nothing before they are read.
function countsIntro(label: TrafficCoverageViewModel['label'], counts: TrafficCounts | null) {
  if (!counts) {
    return null;
  }
  return counts.countedAt ? label('ui.counts.intro', windowText(label, { windowDays: counts.windowDays, windowHours: counts.windowHours }), summedText(counts.countedAt)) : label('ui.counts.notSummed');
}

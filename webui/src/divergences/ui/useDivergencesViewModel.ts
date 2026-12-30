// The ViewModel of the Contract vs traffic screen (PRD §19), zone by zone: the header with « Run comparison now », which
// reads every zone again since Foundry compares each contract with its traffic when it is read (1), the filters of the field-level
// divergences, breaking or not (2), the divergences, each with its finding, impact and level (3; E2.9, E2.11), the coverage
// of each contract by its traffic (3; E2.18), the counts of the traffic every replica kept, summed, which survive a restart
// (3; FR-102, FR-103: names and numbers only, « no traffic observed » for an operation nobody called), the secondary source of each contract compared with its primary, never changed
// (4), and the traffic no contract claims, each flow with its host and the line that would bind it (5; E2.4). Foundry never
// writes that line itself: the person adds it to her team folder, or sets the label in Microcks. « Review » opens the
// divergence detail of an operation: the field-level differences, what the contract declares, what the traffic shows, the
// traces that prove it and « Who is right? » (E2.6, E2.10, E2.13), whose update of the contract opens in the preview of the
// contract correction. Every figure comes from the HTTP resources.
//
// Each zone is read alone: one that fails says so and leaves the others shown. Every answer is dropped when the API changes
// or the screen ends before it comes. The detail is the operation Foundry lists now: when it is no more listed the list is
// shown again, and the detail is derived, never copied. While a choice of « Who is right? » is sent the detail cannot be
// left; the update previewed replaces the screen until its Back.
import { useCallback, useEffect, useEffectEvent, useMemo, useRef, useState } from 'react';
import type { ContractSources, CorrectionPreview, DivergenceFollowUps, FieldDivergenceList, FollowUp, TrafficBindings, TrafficCounts, TrafficCoverage } from '../../shared/kernel/foundry';
import type { DivergencesGateway } from '../application/DivergencesGateway';
import { windowText } from '../../shared/application/contractCoverage';
import {
  FILTERS, declaredText, divergenceRows, fieldOf, filterCounts, filtered, findingText, impactText, levelText, observedText,
  operationImpactText, operations, placeText, traceText, type Filter, type Operation
} from '../application/divergences';
import { differingText, mappableApis, mappingSnippet, secondarySources } from '../application/flows';
import { countRows, summedText, type CountRow } from '../application/trafficCounts';
import { sourceText } from '../../shared/kernel/flows';
import { followUpOf, replaced, stateText } from '../application/followUp';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../shared/kernel/labels';
import { useFocus, type FocusNode } from './useFocus';

export type DivergencesViewModelInput = {
  api: DivergencesGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type DivergencesViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // The update of the contract previewed, which replaces the zones under the header until its Back.
  correcting: CorrectionPreview | null;
  closeCorrection: () => void;
  // « Run comparison now », on the list only: busy until every zone has answered again.
  compare: { text: string; disabled: boolean; run: () => void } | null;
  // The coverage as read (null before it), for the zone that shows it.
  coverage: { data: TrafficCoverage | null; intro: string | null };
  // The counts of each operation, summed from every replica (null intro before they are read).
  counts: { intro: string | null; rows: CountRow[]; none: string | null };
  // The operation under review, with what « Who is right? » needs; null when the list is shown.
  detail: {
    key: string;
    back: { text: string; disabled: boolean; run: () => void };
    titleNode: FocusNode;
    api: string;
    operation: string;
    impact: { kind: string; text: string };
    chips: { key: string; text: string }[];
    differences: {
      key: string;
      place: string;
      declared: string;
      observed: string;
      impact: { kind: string; text: string };
      level: { kind: string; text: string };
      rule: string;
      followUp: string;
    }[];
    declared: { key: string; place: string; text: string }[];
    observed: {
      key: string;
      field: string;
      place: string;
      text: string;
      traces: { key: string; trace: string; text: string }[];
      none: string | null;
      more: string | null;
    }[];
    followUp: {
      operation: Operation;
      followUps: DivergenceFollowUps | null;
      onAnswered: (answered: FollowUp) => void;
      onPreview: (preview: CorrectionPreview) => void;
      onBusy: (busy: boolean) => void;
    };
  } | null;
  divergences: {
    intro: string;
    filters: { choice: Filter; text: string; count: number; pressed: boolean; select: () => void }[];
    rows: {
      key: string;
      api: string;
      operation: string;
      unread: string | null;
      finding: string;
      impact: { kind: string; text: string };
      level: { kind: string; text: string };
      followUp: string;
      review: { ariaLabel: string; text: string; run: () => void };
    }[];
    none: boolean;
    unreached: { key: string; text: string }[];
  };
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

export const useDivergencesViewModel = ({ api, labels, onRefusal }: DivergencesViewModelInput): DivergencesViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));

  const [sources, setSources] = useState<ContractSources | null>(null);
  const [bindings, setBindings] = useState<TrafficBindings | null>(null);
  const [coverage, setCoverage] = useState<TrafficCoverage | null>(null);
  const [trafficCounts, setTrafficCounts] = useState<TrafficCounts | null>(null);
  const [divergences, setDivergences] = useState<FieldDivergenceList | null>(null);
  const [followUps, setFollowUps] = useState<DivergenceFollowUps | null>(null);
  const [filter, setFilter] = useState<Filter>('all');
  const [reviewed, setReviewed] = useState<string | null>(null);
  const [mapping, setMapping] = useState<string | null>(null);
  const [chosen, setChosen] = useState(0);
  const [update, setUpdate] = useState<CorrectionPreview | null>(null);
  const [following, setFollowing] = useState(false);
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
      setDivergences(null);
      setFollowUps(null);
      setReviewed(null);
      setMapping(null);
      setChosen(0);
      setUpdate(null);
      setFollowing(false);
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
      read(() => api.fieldDivergences(), setDivergences),
      read(() => api.trafficCoverage(), setCoverage),
      read(() => api.trafficCounts(), setTrafficCounts),
      read(() => api.divergenceFollowUps(), setFollowUps)
    ]).then(() => mine === scope.current && setComparing(false));
    return () => {
      if (scope.current === mine) {
        scope.current++;
      }
    };
  }, [api, round]);

  const rows = divergenceRows(divergences);
  const counts = filterCounts(rows);
  const shown = filtered(rows, filter);
  const apis = mappableApis(bindings);
  const listed = useMemo(() => operations(divergences), [divergences]);
  const detail = listed.find(operation => operation.key === reviewed) ?? null;
  const secondaries = secondarySources(sources);
  const countsShown = countRows(label, trafficCounts);

  const detailModel: DivergencesViewModel['detail'] = detail
    ? {
        key: detail.key,
        back: { text: label('ui.divergences.title'), disabled: following, run: () => !following && setReviewed(null) },
        titleNode: nodeOf('detail-title'),
        api: detail.api,
        operation: detail.operation,
        impact: { kind: detail.impact, text: operationImpactText(label, detail) },
        chips: [
          { key: 'source', text: detail.source },
          { key: 'calls', text: label('ui.divergence.calls', detail.calls) },
          ...(detail.unreadCalls > 0 ? [{ key: 'unread', text: label('ui.divergence.unread', detail.unreadCalls) }] : []),
          ...(detail.unlisted > 0 ? [{ key: 'unlisted', text: label('ui.divergence.unlisted', detail.unlisted) }] : []),
          ...(detail.unnamedFields > 0 ? [{ key: 'unnamed', text: label('ui.divergence.unnamed', detail.unnamedFields) }] : [])
        ],
        differences: detail.divergences.map((divergence, index) => ({
          key: `${index}`,
          place: placeText(divergence),
          declared: declaredText(label, divergence.declared),
          observed: observedText(label, divergence),
          impact: { kind: divergence.impact, text: impactText(label, divergence) },
          level: { kind: divergence.level, text: levelText(label, divergence) },
          rule: divergence.rule,
          followUp: stateText(label, followUpOf(followUps, detail, divergence))
        })),
        declared: detail.divergences.map((divergence, index) => ({
          key: `${index}`, place: placeText(divergence), text: declaredText(label, divergence.declared)
        })),
        observed: detail.divergences.map((divergence, index) => ({
          key: `${index}`,
          field: fieldOf(divergence),
          place: placeText(divergence),
          text: observedText(label, divergence),
          traces: divergence.evidence.map(trace => ({ key: trace, trace, text: traceText(trace) })),
          none: divergence.evidence.length === 0 ? label('ui.divergence.evidence.none') : null,
          more: divergence.evidence.length > 0 && divergence.unlistedEvidence > 0 ? label('ui.divergence.evidence.more', divergence.unlistedEvidence) : null
        })),
        followUp: {
          operation: detail,
          followUps,
          onAnswered: answered => setFollowUps(current => replaced(current, answered)),
          onPreview: setUpdate,
          onBusy: setFollowing
        }
      }
    : null;

  const opened = mapping !== null && apis.length > 0 ? mapping : null;
  const candidate = apis[chosen] ?? apis[0];
  // One service may be listed once per host.
  const flows = (bindings?.unmatched ?? []).map(flow => ({ ...flow, key: JSON.stringify([flow.service, flow.host ?? null]) }));

  return {
    label,
    correcting: update,
    closeCorrection: () => setUpdate(null),
    compare: detail || update
      ? null
      : { text: label('ui.divergences.compare'), disabled: comparing, run: () => !comparing && setRound(current => current + 1) },
    coverage: { data: coverage, intro: coverage ? label('ui.coverage.traffic.intro', windowText(label, coverage)) : null },
    counts: {
      intro: countsIntro(label, trafficCounts),
      rows: countsShown,
      none: trafficCounts && countsShown.length === 0 ? label('ui.counts.none') : null
    },
    detail: detailModel,
    divergences: {
      intro: label('ui.divergences.fields.intro', divergences?.algorithm ?? ''),
      filters: FILTERS.map(choice => ({
        choice,
        text: label(`ui.divergences.filter.${choice}`),
        count: counts[choice],
        pressed: filter === choice,
        select: () => setFilter(choice)
      })),
      rows: shown.map(row => ({
        key: row.key,
        api: row.api,
        operation: row.operation,
        unread: row.unreadCalls > 0 ? label('ui.divergence.unread', row.unreadCalls) : null,
        finding: findingText(label, row.divergence),
        impact: { kind: row.divergence.impact, text: impactText(label, row.divergence) },
        level: { kind: row.divergence.level, text: levelText(label, row.divergence) },
        followUp: stateText(label, followUpOf(followUps, row, row.divergence)),
        review: {
          ariaLabel: label('ui.divergences.reviewOf', row.operation, row.api),
          text: label('ui.divergences.review'),
          run: () => {
            setReviewed(`${row.api} ${row.operation}`);
            focusOn('detail-title');
          }
        }
      })),
      none: shown.length === 0 && divergences !== null,
      unreached: (divergences?.unreached ?? []).map(source => ({ key: source, text: label('ui.divergences.unreached', source) }))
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
function countsIntro(label: DivergencesViewModel['label'], counts: TrafficCounts | null) {
  if (!counts) {
    return null;
  }
  return counts.countedAt ? label('ui.counts.intro', windowText(label, { windowDays: counts.windowDays, windowHours: counts.windowHours }), summedText(counts.countedAt)) : label('ui.counts.notSummed');
}

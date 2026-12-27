// The ViewModel of the catalogue page of the portal (FR-101, FR-102, NFR-01, NFR-03), standalone only: each REST, Events
// and GraphQL API, labelled with its protocol (EP-001-S16), Foundry listed under the filters chosen (« Toutes », « Mes API », « Sans propriétaire », and a protocol, which add up), with its
// owner (its team, « Sans propriétaire » or « propriétaire inconnu »), its version, when Microcks imported it and its dated
// contract / traffic divergences, never a verdict (EP-001-S10), and when the catalogue was last verified, « ancienne »
// once Foundry finds it stale. Read only: the page reads what the last pass of the projection kept, never Microcks;
// Foundry filters and dates it. From an API, the page of its operations (FR-103). Beside them, the « Changements
// récents » panel (FR-301, NFR-03): each comparison Foundry kept, whatever the filters, and from it or from an API, its
// « Changements » page. The state filter (« Sans contrat », « Contrat proposé ») finds the APIs seen only in the traffic
// (EP-001-S15, FR-107), each « sans contrat » with the dated review of its proposed contract, which opens it, and « Avec
// écarts » those with a divergence their team did not accept (EP-001-S10). A refusal is shown by the shell; an answer is
// dropped when it is no longer the one asked for (a new API, other filters, or the end of the screen). Foundry counts the
// APIs listed and their teams, and those of each scope under the other filters, and sorts them by last verification or by
// name (EP-001-S19); the page sorts them by the points of their contract, which it reads apart; the counts stay shown while other filters are read.
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ApiScore, Catalogue, CatalogueCounts, CatalogueScope, CatalogueState } from '../../../shared/kernel/foundry';
import type { CatalogueGateway } from '../../application/CatalogueGateway';
import { catalogueIndexUrl, catalogueRows, countsText, foundrySort, inOrder, protocolText, recentChangeLines, recentDivergenceLines, reliabilityLines, scopeText, verificationText, verifiedOnText, type CatalogueOrder, type CatalogueRow, type RecentChangeLine, type RecentDivergenceLine, type ReliabilityLine } from '../../application/catalogue';
import { changeText } from '../../../shared/kernel/changes';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';

export type CatalogueViewModelInput = {
  api: CatalogueGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Opens the « Changements » page of an API, by its name.
  onChanges: (api: string) => void;
  // Opens the page of the operations of an API, by its name (FR-103).
  onOperations: (api: string) => void;
  // Opens the proposed contract of an API without contract, by its name.
  onProposed: (api: string) => void;
  // Another value reads the catalogue again: an API received an owner.
  round?: number;
};

export type ScopeChoice = { value: CatalogueScope; label: string; chosen: boolean };
export type StateChoice = { value: CatalogueState; label: string; chosen: boolean };
// A protocol the filter offers, by its name in Foundry's answer, under its label on the page.
export type ProtocolChoice = { value: string; label: string; chosen: boolean };
export type SortChoice = { value: CatalogueOrder; label: string };

export type CatalogueViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Once the catalogue is read.
  rows: CatalogueRow[] | null;
  // When the catalogue is read and lists no API: none yet, or none under the filters chosen.
  empty: string | null;
  // « vérifié il y a 8 min », « ancienne · vérifié il y a 7 j 1 h »; none before the first verification.
  verification: string | null;
  // The date of the last verification as Foundry gives it, and as the person reads it in their time; none before the first.
  verifiedAt: string | null;
  verifiedOn: string | null;
  stale: boolean;
  // « 24 API · 6 équipes », as Foundry counted the APIs listed and their teams (EP-001-S19); none before its first count.
  counts: string | null;
  // Each scope with the number of APIs Foundry counted for it under the other filters: « Mes API · 12 ».
  scopes: ScopeChoice[];
  chooseScope: (scope: CatalogueScope) => void;
  // The protocol chosen, '' for every protocol, and those the protocol filter offers (Foundry's), each under its label.
  // Choosing the protocol already chosen puts it down: every protocol again.
  protocol: string;
  protocols: ProtocolChoice[];
  chooseProtocol: (protocol: string) => void;
  // The state chosen, '' for every state, and the states the filter offers; the one already chosen is put down the same way.
  state: CatalogueState | '';
  states: StateChoice[];
  chooseState: (state: CatalogueState | '') => void;
  // The order chosen, by last verification first as the mock-up shows it, and the orders offered (EP-001-S19), then by the
  // points for the agents or for the humans, the APIs without points last; that order is offered once an API has points to compare.
  sort: CatalogueOrder;
  sorts: SortChoice[];
  chooseSort: (sort: CatalogueOrder) => void;
  // The « Changements récents » panel once the catalogue is read, and what it says when Foundry kept no comparison.
  recentChanges: RecentChangeLine[] | null;
  recentEmpty: string | null;
  // The divergences no team accepted, after the comparisons, the most recently seen first (EP-001-S21); none before the catalogue is read.
  recentDivergences: RecentDivergenceLine[] | null;
  // The « Fiabilité du catalogue » panel once the catalogue is read, over the whole catalogue (EP-001-S20); none before the first pass.
  reliability: ReliabilityLine[] | null;
  // The address of the index of the catalogue for an agent, at the root of Foundry (EP-002-S02, FR-202).
  indexUrl: string;
  openChanges: (api: string) => void;
  openOperations: (api: string) => void;
  openProposed: (api: string) => void;
};

const SCOPES: CatalogueScope[] = ['all', 'mine', 'common'];
const STATES: CatalogueState[] = ['without-contract', 'proposed', 'divergences'];
const SORTS: CatalogueOrder[] = ['verified', 'name'];
const SORTS_BY_POINTS: CatalogueOrder[] = ['agents', 'humans'];

export function useCatalogueViewModel({ api, labels, onRefusal, onChanges, onOperations, onProposed, round = 0 }: CatalogueViewModelInput): CatalogueViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [catalogue, setCatalogue] = useState<Catalogue | null>(null);
  const [scope, setScope] = useState<CatalogueScope>('all');
  const [protocol, setProtocol] = useState('');
  const [state, setState] = useState<CatalogueState | ''>('');
  const [sort, setSort] = useState<CatalogueOrder>('verified');
  const [scores, setScores] = useState<ApiScore[]>([]);
  const askedSort = foundrySort(sort);
  // The protocols offered and the counts stay while other filters are read.
  const [protocols, setProtocols] = useState<string[]>([]);
  const [counts, setCounts] = useState<CatalogueCounts | null>(null);
  // The reading of one API under one set of filters: a new API, other filters, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setCatalogue(null);
    api.catalogue({ scope, protocol: protocol || null, state: state || null, sort: askedSort }).then(read => {
      if (thisReading === reading.current) {
        setCatalogue(read);
        setProtocols(read.protocols);
        setCounts(read.counts ?? null);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    return () => {
      reading.current++;
    };
  }, [api, scope, protocol, state, askedSort, round]);

  // Beside the catalogue, never before it: the cards are shown without their status until Foundry gives them, or fails to.
  useEffect(() => {
    let open = true;
    api.contractScores().then(read => {
      if (open) {
        setScores(read);
      }
    }, () => undefined);
    return () => {
      open = false;
    };
  }, [api, round]);

  const filtered = scope !== 'all' || protocol !== '' || state !== '';
  return {
    label,
    rows: catalogue && catalogueRows(label, inOrder(catalogue.apis, scores, sort), scores),
    empty: catalogue && catalogue.apis.length === 0 ? label(filtered ? 'ui.catalogue.emptyFiltered' : 'ui.catalogue.empty') : null,
    verification: catalogue && verificationText(label, catalogue),
    verifiedAt: catalogue?.verifiedAt ?? null,
    verifiedOn: verifiedOnText(catalogue?.verifiedAt ?? null),
    stale: catalogue?.stale ?? false,
    counts: countsText(label, counts),
    scopes: SCOPES.map(value => ({ value, label: scopeText(label, value, counts), chosen: value === scope })),
    chooseScope: setScope,
    protocol,
    protocols: protocols.map(value => ({ value, label: protocolText(label, value), chosen: value === protocol })),
    chooseProtocol: chosen => setProtocol(current => (current === chosen ? '' : chosen)),
    state,
    states: STATES.map(value => ({ value, label: label(`ui.catalogue.state.${value}`), chosen: value === state })),
    chooseState: chosen => setState(current => (current === chosen ? '' : chosen)),
    sort,
    sorts: [...SORTS, ...(scores.length > 0 ? SORTS_BY_POINTS : [])].map(value => ({ value, label: label(`ui.catalogue.sort.${value}`) })),
    chooseSort: setSort,
    recentChanges: catalogue && recentChangeLines(label, catalogue.recentChanges, change => changeText(labels, change)),
    recentEmpty: catalogue && catalogue.recentChanges.length === 0 && (catalogue.recentDivergences ?? []).length === 0 ? label('ui.catalogue.recent.empty') : null,
    recentDivergences: catalogue && recentDivergenceLines(label, catalogue.recentDivergences),
    reliability: catalogue && reliabilityLines(label, catalogue.reliability),
    indexUrl: catalogueIndexUrl(api),
    openChanges: onChanges,
    openOperations: onOperations,
    openProposed: onProposed
  };
}

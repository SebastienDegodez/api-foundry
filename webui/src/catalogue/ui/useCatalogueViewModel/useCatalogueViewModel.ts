// The ViewModel of the catalogue page of the portal (FR-101, FR-102, NFR-01, NFR-03), standalone only: each API Foundry
// listed under the filters chosen, which add up (a scope, a protocol, a state), with what says which API it is and whether a
// version proposed breaks; its other facts are on its page and in « Qualité ». Read only: the page reads what the last pass
// of the projection kept, never Microcks; Foundry filters, sorts and dates it, and the page says when it is « ancienne ». A
// refusal is shown by the shell; an answer is dropped when it is no longer the one asked for (a new API, other filters, or the
// end of the screen); the counts stay shown while other filters are read.
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { Catalogue, CatalogueCounts, CatalogueScope, CatalogueSort, CatalogueState } from '../../../shared/kernel/foundry';
import type { CatalogueGateway } from '../../application/CatalogueGateway';
import { catalogueRows, countsText, verificationText, type ApiEntry, type CatalogueRow } from '../../application/catalogue';
import { protocolText } from '../../../shared/kernel/apiFacts';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';

export type CatalogueViewModelInput = {
  api: CatalogueGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Opens a page of an API, by its name.
  onOpen: (page: ApiEntry, api: string) => void;
  // Another value reads the catalogue again: an API received an owner.
  round?: number;
};

export type ScopeChoice = { value: CatalogueScope; label: string; chosen: boolean };
export type StateChoice = { value: CatalogueState; label: string; chosen: boolean };
// A protocol the filter offers, by its name in Foundry's answer, under its label on the page.
export type ProtocolChoice = { value: string; label: string; chosen: boolean };
export type SortChoice = { value: CatalogueSort; label: string };

export type CatalogueViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Once the catalogue is read.
  rows: CatalogueRow[] | null;
  // When the catalogue is read and lists no API: none yet, or none under the filters chosen.
  empty: string | null;
  // « ancienne · vérifié il y a 7 j 1 h » once Foundry finds the catalogue stale; none otherwise, « Qualité » dates it.
  staleness: string | null;
  // « 24 API · 6 équipes », as Foundry counted the APIs listed and their teams (EP-001-S19); none before its first count.
  counts: string | null;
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
  // How many protocols and states are chosen, so that a filter put away still shows it narrows the list.
  refined: number;
  // The order chosen, by last verification first, and the orders offered, Foundry's (EP-001-S19).
  sort: CatalogueSort;
  sorts: SortChoice[];
  chooseSort: (sort: CatalogueSort) => void;
  open: (page: ApiEntry, api: string) => void;
};

const SCOPES: CatalogueScope[] = ['all', 'mine', 'common'];
const STATES: CatalogueState[] = ['without-contract', 'proposed', 'divergences'];
const SORTS: CatalogueSort[] = ['verified', 'name'];

export function useCatalogueViewModel({ api, labels, onRefusal, onOpen, round = 0 }: CatalogueViewModelInput): CatalogueViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [catalogue, setCatalogue] = useState<Catalogue | null>(null);
  const [scope, setScope] = useState<CatalogueScope>('all');
  const [protocol, setProtocol] = useState('');
  const [state, setState] = useState<CatalogueState | ''>('');
  const [sort, setSort] = useState<CatalogueSort>('verified');
  // The protocols offered and the counts stay while other filters are read.
  const [protocols, setProtocols] = useState<string[]>([]);
  const [counts, setCounts] = useState<CatalogueCounts | null>(null);
  // The reading of one API under one set of filters: a new API, other filters, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setCatalogue(null);
    api.catalogue({ scope, protocol: protocol || null, state: state || null, sort }).then(read => {
      if (thisReading === reading.current) {
        setCatalogue(read);
        setProtocols(read.protocols);
        setCounts(read.counts ?? null);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    return () => {
      reading.current++;
    };
  }, [api, scope, protocol, state, sort, round]);

  const filtered = scope !== 'all' || protocol !== '' || state !== '';
  return {
    label,
    rows: catalogue && catalogueRows(label, catalogue.apis),
    empty: catalogue && catalogue.apis.length === 0 ? label(filtered ? 'ui.catalogue.emptyFiltered' : 'ui.catalogue.empty') : null,
    staleness: catalogue?.stale ? verificationText(label, catalogue) : null,
    counts: countsText(label, counts),
    scopes: SCOPES.map(value => ({ value, label: label(`ui.catalogue.scope.${value}`), chosen: value === scope })),
    chooseScope: setScope,
    protocol,
    protocols: protocols.map(value => ({ value, label: protocolText(label, value), chosen: value === protocol })),
    chooseProtocol: chosen => setProtocol(current => (current === chosen ? '' : chosen)),
    state,
    states: STATES.map(value => ({ value, label: label(`ui.catalogue.state.${value}`), chosen: value === state })),
    chooseState: chosen => setState(current => (current === chosen ? '' : chosen)),
    refined: [protocol, state].filter(Boolean).length,
    sort,
    sorts: SORTS.map(value => ({ value, label: label(`ui.catalogue.sort.${value}`) })),
    chooseSort: setSort,
    open: onOpen
  };
}

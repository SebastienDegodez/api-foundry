// The ViewModel of the page of an API and of its operations (FR-103, FR-105, NFR-03), standalone only: the card of the
// API (its owner, its version), the address of its mock to copy, the date of the last pass (« ancienne » once stale), its
// operations by group, and, once one is chosen, the fields of its request with their type and the rules of the contract,
// and its examples reviewed and delivered, then apart those the team's rule accepted (EP-001-S07); the traffic counted of the
// API and of the operation, each field in how many calls of recette it appears (EP-001-S11); its context for an agent, the
// same page Foundry writes in Markdown, copied with one click (EP-002-S01, FR-206); its trial on the mock of the API,
// opened and closed from the card of the mock, once Foundry pre-filled one (EP-001-S08, FR-104, FR-105).
// Read only: the page reads what the last pass of the projection kept, never Microcks. An operation the version in force
// no longer holds is said on the page, with the way back to the page of the API; any other refusal is shown by the
// shell. An answer is dropped when it is no longer the one asked for (another API or operation, a new gateway, or the end
// of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ApiPage } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, techniqueLabel, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { OperationsGateway } from '../../application/OperationsGateway';
import type { TryOnMockViewModelInput } from '../useTryOnMockViewModel/useTryOnMockViewModel';
import { apiTrafficText, cardLine, consumerLines, exampleLines, fieldRows, operationGroups, operationTrafficText, verifiedText, type ConsumerLines, type ExampleLines, type FieldRow, type OperationGroup, type VerbAndPath, verbAndPath } from '../../application/operations';

export type OperationPageViewModelInput = {
  api: OperationsGateway;
  // The name of the API whose page is open.
  name: string;
  // The operation the page opens on, as its page names it (one the search found, EP-001-S05); none for the page of the API.
  operation?: string | null;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Back to the catalogue.
  onBack: () => void;
  // Writes the address of the mock, or the context of the operation, where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
};

// The operation chosen: its fields, and its examples reviewed and delivered, then apart those of the team's rule (EP-001-S07);
// its traffic counted, dated, and whether the column « Vu dans le trafic » is shown, once it was observed (EP-001-S11).
export type OperationView = {
  name: string;
  key: string;
  group: string | null;
  rows: FieldRow[];
  examples: ExampleLines;
  traffic: string | null;
  trafficStale: boolean;
  seenColumn: boolean;
  // The services seen calling it in the traffic counted, dated (EP-003-S01); none before Foundry counted it.
  consumers: ConsumerLines | null;
} & VerbAndPath;

export type OperationPageViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  name: string;
  // Once the page is read.
  card: string | null;
  verified: string | null;
  stale: boolean;
  // The operations of the API observed in its traffic counted, dated (EP-001-S11); none before Foundry counted it.
  traffic: string | null;
  trafficStale: boolean;
  mockUrl: string | null;
  copied: boolean;
  // Once the context of the operation chosen is in the clipboard (EP-002-S01).
  contextCopied: boolean;
  groups: OperationGroup[];
  // The operation chosen, once Foundry answered it.
  chosen: string | null;
  operation: OperationView | null;
  // « Opération introuvable dans la version en vigueur », when the version in force no longer holds the one chosen.
  notFound: string | null;
  choose: (operation: string) => void;
  backToApi: () => void;
  copy: () => void;
  // Copies the context of the operation chosen for an agent, as Foundry writes it in Markdown (FR-206).
  copyContext: () => void;
  // Whether the operation chosen offers its trial on the mock (EP-001-S08): Foundry knows Microcks and pre-filled it.
  canTry: boolean;
  trying: boolean;
  // What the panel of the trial reads, once it is open.
  trial: TryOnMockViewModelInput | null;
  // Opens the trial from the card of the mock, or closes it.
  toggleTrial: () => void;
  back: () => void;
};

const NOT_FOUND = 'OperationNotFound';

const clipboard = (text: string) => navigator.clipboard.writeText(text);

export function useOperationPageViewModel({ api, name, operation: opening = null, labels, onRefusal, onBack, copyText = clipboard }: OperationPageViewModelInput): OperationPageViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [page, setPage] = useState<ApiPage | null>(null);
  const [chosen, setChosen] = useState<string | null>(opening);
  const [notFound, setNotFound] = useState<Refusal | null>(null);
  const [copied, setCopied] = useState(false);
  const [contextCopied, setContextCopied] = useState(false);
  const [trying, setTrying] = useState(false);
  // The reading of one page through one gateway: another API or operation, a new gateway, or the end of the screen, closes
  // it. The operation chosen belongs to the API: app/ opens the page of another API as a new screen.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setNotFound(null);
    setCopied(false);
    setContextCopied(false);
    setTrying(false);
    const read = chosen === null ? api.apiPage(name) : api.operationPage(name, chosen);
    read.then(answer => {
      if (thisReading === reading.current) {
        setPage(answer);
      }
    }, error => {
      if (thisReading !== reading.current) {
        return;
      }
      const refusal = refusalOf(error);
      if (refusal.reason === NOT_FOUND) {
        setNotFound(refusal);
        return;
      }
      reportRefusal(refusal);
    });
    return () => {
      reading.current++;
    };
  }, [api, name, chosen]);

  const shown = page?.name === name ? page : null;
  const operation = shown?.operation && shown.operation.operation === chosen && !notFound ? shown.operation : null;
  const trial = operation?.trial ?? null;
  return {
    label,
    name,
    card: shown && cardLine(label, shown),
    verified: shown && verifiedText(label, shown),
    stale: shown?.stale ?? false,
    traffic: shown && apiTrafficText(label, shown.traffic),
    trafficStale: shown?.traffic?.stale ?? false,
    mockUrl: shown?.mockUrl ?? null,
    copied,
    contextCopied,
    groups: shown ? operationGroups(label, shown.operations) : [],
    chosen,
    operation: operation && {
      name: operation.operation, key: operation.key, ...verbAndPath(operation.key), group: operation.group, rows: fieldRows(label, operation.fields, operation.traffic),
      examples: exampleLines(label, technique => techniqueLabel(labels, technique), operation.examples),
      traffic: operationTrafficText(label, operation.traffic),
      trafficStale: operation.traffic?.stale ?? false,
      seenColumn: operation.traffic?.observed ?? false,
      consumers: consumerLines(label, operation.traffic)
    },
    notFound: notFound && refusalText(labels, notFound),
    choose: setChosen,
    backToApi: () => setChosen(null),
    copy: () => {
      const thisReading = reading.current;
      if (shown?.mockUrl) {
        copyText(shown.mockUrl).then(() => thisReading === reading.current && setCopied(true), error => onRefusal(refusalOf(error)));
      }
    },
    copyContext: () => {
      const thisReading = reading.current;
      if (operation) {
        api.operationContext(name, operation.operation)
          .then(copyText)
          .then(() => thisReading === reading.current && setContextCopied(true), error => onRefusal(refusalOf(error)));
      }
    },
    canTry: trial !== null,
    trying: trying && trial !== null,
    trial: trying && operation && trial ? { api, name, operation: operation.operation, trial, labels } : null,
    toggleTrial: () => setTrying(open => !open),
    back: onBack
  };
}

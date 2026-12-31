// The ViewModel of a query or of a modification of a GraphQL API (FR-101, FR-103, FR-105): the operation as Foundry read it, the type
// shown, the first until the person chooses another, and what they copied of its call. An answer that arrives once another operation,
// API or gateway is asked, or after the end of the screen, is dropped; a refusal is shown by the shell.
import { useEffect, useEffectEvent, useMemo, useRef, useState } from 'react';
import type { GraphQlOperationPage } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { graphQlOperationView, type CopiedText, type OperationView, type TypesView, type TypeView } from '../../application/graphQl';
import type { OperationsGateway } from '../../application/OperationsGateway';

export type GraphQlOperationViewModelInput = {
  api: Pick<OperationsGateway, 'graphQlOperation'>;
  // The API and the operation chosen, as its page names them.
  name: string;
  operation: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Writes a text of the call where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
};

export type GraphQlOperationViewModel = {
  label: Label;
  // None until Foundry answered.
  operation: OperationView | null;
  // The type shown of those the person receives, and the input type shown of those to read apart; none without type.
  type: TypeView | null;
  chooseType: (key: string) => void;
  input: TypeView | null;
  chooseInput: (key: string) => void;
  copy: (text: CopiedText) => void;
  // The last text copied; none before.
  copied: CopiedText['key'] | null;
};

const clipboard = (text: string) => navigator.clipboard.writeText(text);

const shown = (types: TypesView | undefined, chosen: string | null) => types?.choices.find(type => type.key === chosen) ?? types?.choices[0] ?? null;

export function useGraphQlOperationViewModel({ api, name, operation, labels, onRefusal, copyText = clipboard }: GraphQlOperationViewModelInput): GraphQlOperationViewModel {
  const label = useMemo<Label>(() => (key, ...parameters) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal) => onRefusal(refusal));
  const [page, setPage] = useState<GraphQlOperationPage | null>(null);
  const [chosenType, setChosenType] = useState<string | null>(null);
  const [chosenInput, setChosenInput] = useState<string | null>(null);
  const [copied, setCopied] = useState<CopiedText['key'] | null>(null);
  // The reading a copy belongs to: one that ends after the person left the operation says nothing.
  const reading = useRef(0);

  useEffect(() => {
    let asked = true;
    setPage(null);
    setChosenType(null);
    setChosenInput(null);
    setCopied(null);
    api.graphQlOperation(name, operation).then(answer => asked && setPage(answer), error => asked && reportRefusal(refusalOf(error)));
    return () => {
      asked = false;
      reading.current++;
    };
  }, [api, name, operation]);

  const view = useMemo(() => page && graphQlOperationView(label, page), [label, page]);
  return {
    label,
    operation: view,
    type: shown(view?.types, chosenType),
    chooseType: setChosenType,
    input: shown(view?.inputs, chosenInput),
    chooseInput: setChosenInput,
    copy: ({ key, text }) => {
      const thisReading = reading.current;
      setCopied(null);
      copyText(text).then(() => thisReading === reading.current && setCopied(key), error => onRefusal(refusalOf(error)));
    },
    copied
  };
}

// The ViewModel of a query or of a modification of a GraphQL API (FR-101, FR-103, FR-105): the operation as Foundry read it, the type
// shown and the example shown, the first of each until the person chooses another, and what they copied. An answer that arrives once another operation,
// API or gateway is asked, or after the end of the screen, is dropped; a refusal is shown by the shell.
import { useEffect, useEffectEvent, useMemo, useRef, useState } from 'react';
import type { GraphQlOperationPage } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { CopiedText } from '../../application/copiedText';
import type { GraphQlExampleView } from '../../application/graphQlMock';
import { graphQlOperationView, type OperationView, type TypesView, type TypeView } from '../../application/graphQl';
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
  // The example shown; none without example.
  example: GraphQlExampleView | null;
  chooseExample: (key: string) => void;
  copy: (text: CopiedText) => void;
  // The last text copied; none before.
  copied: string | null;
};

const clipboard = (text: string) => navigator.clipboard.writeText(text);

const shown = (types: TypesView | undefined, chosen: string | null) => types?.choices.find(type => type.key === chosen) ?? types?.choices[0] ?? null;

export function useGraphQlOperationViewModel({ api, name, operation, labels, onRefusal, copyText = clipboard }: GraphQlOperationViewModelInput): GraphQlOperationViewModel {
  const label = useMemo<Label>(() => (key, ...parameters) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal) => onRefusal(refusal));
  const [page, setPage] = useState<GraphQlOperationPage | null>(null);
  const [chosenType, setChosenType] = useState<string | null>(null);
  const [chosenInput, setChosenInput] = useState<string | null>(null);
  const [copied, setCopied] = useState<string | null>(null);
  const [chosenExample, setChosenExample] = useState<string | null>(null);
  // What a copy belongs to: one that ends after the person left the operation, or chose another example, says nothing.
  const reading = useRef(0);

  useEffect(() => {
    let asked = true;
    setPage(null);
    setChosenType(null);
    setChosenInput(null);
    setChosenExample(null);
    setCopied(null);
    api.graphQlOperation(name, operation).then(answer => asked && setPage(answer), error => asked && reportRefusal(refusalOf(error)));
    return () => {
      asked = false;
      reading.current++;
    };
  }, [api, name, operation]);

  const view = useMemo(() => page && graphQlOperationView(label, page), [label, page]);
  const examples = view?.mock?.examples ?? [];
  return {
    label,
    operation: view,
    type: shown(view?.types, chosenType),
    chooseType: setChosenType,
    input: shown(view?.inputs, chosenInput),
    chooseInput: setChosenInput,
    example: examples.find(one => one.key === chosenExample) ?? examples[0] ?? null,
    chooseExample: key => {
      reading.current++;
      setChosenExample(key);
      setCopied(null);
    },
    copy: ({ key, text }) => {
      const thisReading = reading.current;
      setCopied(null);
      copyText(text).then(() => thisReading === reading.current && setCopied(key), error => onRefusal(refusalOf(error)));
    },
    copied
  };
}

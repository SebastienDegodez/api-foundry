// The ViewModel of a method of a gRPC service (FR-101, FR-103, FR-105): the method as Foundry read it, the message shown of those it takes and
// of those it gives, the list of values and the example shown, the first of each until the person chooses another, and what they copied. An answer that
// arrives once another method, API or gateway is asked, or after the end of the screen, is dropped; a refusal is shown by the shell.
import { useEffect, useEffectEvent, useMemo, useRef, useState } from 'react';
import type { GrpcMethodPage } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { CopiedText } from '../../application/copiedText';
import { grpcMethodView, type GrpcMessageView, type GrpcMethodView, type GrpcValuesView } from '../../application/grpc';
import { shownExample, type MockExampleView } from '../../application/mockExamples';
import type { OperationsGateway } from '../../application/OperationsGateway';

export type GrpcMethodViewModelInput = {
  api: Pick<OperationsGateway, 'grpcMethod'>;
  // The service and the method chosen, as its page names them.
  name: string;
  method: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Writes a text of the call where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
};

// What the person chooses to read among several.
export type GrpcChoice = 'sent' | 'received' | 'enumeration';

export type GrpcMethodViewModel = {
  label: Label;
  // None until Foundry answered.
  method: GrpcMethodView | null;
  // The message shown on each side, and the list of values shown; none without one.
  sent: GrpcMessageView | null;
  received: GrpcMessageView | null;
  enumeration: GrpcValuesView | null;
  choose: (choice: GrpcChoice, key: string) => void;
  // The example shown; none without example.
  example: MockExampleView | null;
  chooseExample: (key: string) => void;
  copy: (text: CopiedText) => void;
  // The last text copied; none before.
  copied: string | null;
};

const clipboard = (text: string) => navigator.clipboard.writeText(text);

const shown = <T extends { key: string }>(choices: T[] | undefined, chosen: string | undefined): T | null => choices?.find(one => one.key === chosen) ?? choices?.[0] ?? null;

export function useGrpcMethodViewModel({ api, name, method, labels, onRefusal, copyText = clipboard }: GrpcMethodViewModelInput): GrpcMethodViewModel {
  const label = useMemo<Label>(() => (key, ...parameters) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal) => onRefusal(refusal));
  const [page, setPage] = useState<GrpcMethodPage | null>(null);
  const [chosen, setChosen] = useState<Partial<Record<GrpcChoice, string>>>({});
  const [chosenExample, setChosenExample] = useState<string | null>(null);
  const [copied, setCopied] = useState<string | null>(null);
  // What a copy belongs to: one that ends after the person left the method, or chose another example, says nothing.
  const reading = useRef(0);

  useEffect(() => {
    let asked = true;
    setPage(null);
    setChosen({});
    setChosenExample(null);
    setCopied(null);
    api.grpcMethod(name, method).then(answer => asked && setPage(answer), error => asked && reportRefusal(refusalOf(error)));
    return () => {
      asked = false;
      reading.current++;
    };
  }, [api, name, method]);

  const view = useMemo(() => page && grpcMethodView(label, page), [label, page]);
  return {
    label,
    method: view,
    sent: shown(view?.read?.sent.choices, chosen.sent),
    received: shown(view?.read?.received.choices, chosen.received),
    enumeration: shown(view?.read?.enumerations, chosen.enumeration),
    choose: (choice, key) => setChosen(before => ({ ...before, [choice]: key })),
    example: shownExample(view?.mock, chosenExample),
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

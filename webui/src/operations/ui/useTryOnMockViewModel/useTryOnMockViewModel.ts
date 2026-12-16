// The ViewModel of the panel « Essayer » of an operation (EP-001-S08, FR-104, FR-105): its one target, the address of the
// mock of the API, shown as text; the reviewed examples whose request Foundry kept, the first chosen by default; the
// request of the example chosen, read only; « Essayer » sends it through Foundry, then the answer of the mock as it is,
// its status and its body, or « mock injoignable » and nothing else. No input: neither another target nor another request.
// A refusal of Foundry is said in the panel, which leaves the page as it is. An answer that arrives after another example
// was chosen, or after the panel closed, is dropped.
import { useCallback, useEffect, useRef, useState } from 'react';
import type { OperationTrial } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Labels } from '../../../shared/kernel/labels';
import type { OperationsGateway } from '../../application/OperationsGateway';
import { requestText, trialChoices, tryOnMock, type TrialChoice, type TrialOutcome } from '../../application/tryOnMock';

export type TryOnMockViewModelInput = {
  api: Pick<OperationsGateway, 'tryExample'>;
  // The API and the operation whose page is open, as the page names them.
  name: string;
  operation: string;
  trial: OperationTrial;
  labels: Labels;
  onClose: () => void;
};

// The answer of the mock as the panel shows it: « statut 201 », its media type and its body, as they came.
export type ShownAnswer = { status: string; mediaType: string; body: string };

export type TryOnMockViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  target: string;
  choices: TrialChoice[];
  chosen: string | null;
  // The request of the example chosen, read only, as it is sent.
  request: string | null;
  sending: boolean;
  answer: ShownAnswer | null;
  unreachable: boolean;
  refusal: string | null;
  choose: (example: string) => void;
  send: () => void;
  close: () => void;
};

export function useTryOnMockViewModel({ api, name, operation, trial, labels, onClose }: TryOnMockViewModelInput): TryOnMockViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [chosen, setChosen] = useState<string | null>(trial.examples[0]?.example ?? null);
  const [sending, setSending] = useState(false);
  const [outcome, setOutcome] = useState<TrialOutcome | null>(null);
  const [refusal, setRefusal] = useState<string | null>(null);
  // Each trial asked: choosing another example, or closing the panel, closes the one before.
  const trying = useRef(0);

  useEffect(() => () => {
    trying.current++;
  }, []);

  const example = trial.examples.find(offered => offered.example === chosen) ?? null;
  return {
    label,
    target: trial.target,
    choices: trialChoices(label, trial),
    chosen: example?.example ?? null,
    request: example && requestText(example.request),
    sending,
    answer: outcome?.kind === 'answer'
      ? { status: label('ui.operations.try.status', outcome.status), mediaType: outcome.mediaType, body: outcome.body }
      : null,
    unreachable: outcome?.kind === 'unreachable',
    refusal,
    choose: picked => {
      trying.current++;
      setChosen(picked);
      setOutcome(null);
      setRefusal(null);
      setSending(false);
    },
    send: () => {
      if (!example) {
        return;
      }
      const thisTrial = ++trying.current;
      setSending(true);
      setOutcome(null);
      setRefusal(null);
      tryOnMock(api, name, operation, example.example).then(answered => {
        if (thisTrial === trying.current) {
          setOutcome(answered);
          setSending(false);
        }
      }, error => {
        if (thisTrial === trying.current) {
          setRefusal(refusalText(labels, refusalOf(error)));
          setSending(false);
        }
      });
    },
    close: onClose
  };
}

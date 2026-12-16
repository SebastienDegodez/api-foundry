// The ViewModel of the trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105): its one target, the
// address of the mock, written and never typed; the examples a person reviewed that pre-fill it, the first chosen by
// default; the request of the one chosen, read only; then, once sent, the answer of the mock as it is, whatever its
// status, or « mock injoignable » and no answer. Nothing to type: the person chooses an example and sends it, Foundry
// sends its request to the mock and nowhere else. A refusal of Foundry is said in the panel, which leaves the page to
// itself. An answer is dropped once another example is chosen, or once the panel is closed.
import { useCallback, useEffect, useRef, useState } from 'react';
import type { MockAnswer, OperationTrial } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { OperationsGateway } from '../../application/OperationsGateway';
import { answerLines, requestText, trialChoices, tryOnMock, type AnswerLines, type TrialChoice } from '../../application/tryOnMock';

export type TryOnMockViewModelInput = {
  api: OperationsGateway;
  // The API and the operation whose page is open.
  name: string;
  operation: string;
  // The trial Foundry pre-filled on the page of the operation.
  trial: OperationTrial;
  labels: Labels;
};

export type TryOnMockViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  target: string;
  choices: TrialChoice[];
  // The request of the example chosen as it is sent; none without an example to try.
  request: string | null;
  sending: boolean;
  answer: AnswerLines | null;
  // « mock injoignable », when the mock did not answer.
  unreachable: string | null;
  refusal: string | null;
  choose: (example: string) => void;
  send: () => void;
};

type Outcome = { kind: 'sending' } | { kind: 'answer'; answer: MockAnswer } | { kind: 'unreachable' } | { kind: 'refused'; refusal: Refusal } | null;

export function useTryOnMockViewModel({ api, name, operation, trial, labels }: TryOnMockViewModelInput): TryOnMockViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [chosen, setChosen] = useState<string | null>(trial.examples[0]?.example ?? null);
  const [outcome, setOutcome] = useState<Outcome>(null);
  // The trial under way: choosing another example, or closing the panel, drops its answer.
  const trying = useRef(0);

  useEffect(() => () => {
    trying.current++;
  }, []);

  const current = trial.examples.find(example => example.example === chosen) ?? trial.examples[0] ?? null;
  return {
    label,
    target: trial.target,
    choices: trialChoices(label, trial, current?.example ?? null),
    request: current && requestText(current.request),
    sending: outcome?.kind === 'sending',
    answer: outcome?.kind === 'answer' ? answerLines(label, outcome.answer) : null,
    unreachable: outcome?.kind === 'unreachable' ? label('ui.operations.try.unreachable') : null,
    refusal: outcome?.kind === 'refused' ? refusalText(labels, outcome.refusal) : null,
    choose: example => {
      trying.current++;
      setChosen(example);
      setOutcome(null);
    },
    send: () => {
      if (!current || outcome?.kind === 'sending') {
        return;
      }
      const thisTrial = ++trying.current;
      setOutcome({ kind: 'sending' });
      tryOnMock(api, name, operation, current.example).then(answer => {
        if (thisTrial === trying.current) {
          setOutcome(answer === 'unreachable' ? { kind: 'unreachable' } : { kind: 'answer', answer });
        }
      }, error => {
        if (thisTrial === trying.current) {
          setOutcome({ kind: 'refused', refusal: refusalOf(error) });
        }
      });
    }
  };
}

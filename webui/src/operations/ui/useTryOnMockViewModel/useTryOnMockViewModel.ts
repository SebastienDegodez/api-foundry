// The ViewModel of the trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105): opened from the card of
// the mock, it shows its one target, the address of the mock, as text; the reviewed examples whose request the last pass
// kept, the first chosen by default; the request of the one chosen, read only; then, once sent, the answer of the mock as
// it is, or « mock injoignable » and no answer. Nothing is typed: no address, no request. A refusal of Foundry is said in
// the panel and leaves the page. An answer is dropped when it is no longer the one asked for (another example, another
// operation, a new gateway, or the end of the screen).
import { useCallback, useEffect, useRef, useState } from 'react';
import type { MockAnswer, OperationTrial } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { OperationsGateway } from '../../application/OperationsGateway';
import { chosenExample, requestText, trialAnswer, trialChoices, tryOnMock, type TrialAnswer, type TrialChoice } from '../../application/tryOnMock';

export type TryOnMockViewModelInput = {
  api: Pick<OperationsGateway, 'tryExample'>;
  // The API and the operation whose page is open; none before an operation is shown.
  name: string;
  operation: string | null;
  // Its trial as the page read it; none when Foundry knows no address of Microcks.
  trial: OperationTrial | null;
  labels: Labels;
};

export type TryOnMockViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Whether the page offers a trial, and whether its panel is open.
  offered: boolean;
  open: boolean;
  toggle: () => void;
  target: string | null;
  choices: TrialChoice[];
  chosen: string | null;
  choose: (example: string) => void;
  // The request of the example chosen, read only.
  request: string | null;
  sending: boolean;
  send: () => void;
  // The answer of the mock as it is, « mock injoignable », or the refusal of Foundry: one of them at most.
  answer: TrialAnswer | null;
  unreachable: string | null;
  refusal: string | null;
};

type TrialState = { of: string; open: boolean; chosen: string | null; sending: boolean; outcome: MockAnswer | 'unreachable' | null; refusal: Refusal | null };

const closed = (of: string): TrialState => ({ of, open: false, chosen: null, sending: false, outcome: null, refusal: null });

export function useTryOnMockViewModel({ api, name, operation, trial, labels }: TryOnMockViewModelInput): TryOnMockViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  // The trial belongs to one operation of one API: another one starts closed, with nothing chosen nor answered.
  const of = `${name}\n${operation ?? ''}`;
  const [kept, setKept] = useState<TrialState>(() => closed(of));
  const state = kept.of === of ? kept : closed(of);
  // The trial asked: another example, another operation, a new gateway, or the end of the screen, closes it.
  const asked = useRef(0);

  useEffect(() => () => {
    asked.current++;
  }, [api, of]);

  const update = (change: Partial<TrialState>) => setKept(previous => ({ ...(previous.of === of ? previous : closed(of)), ...change }));
  const example = chosenExample(trial, state.chosen);
  const offered = trial !== null && operation !== null;
  return {
    label,
    offered,
    open: offered && state.open,
    toggle: () => update({ open: !state.open }),
    target: trial?.target ?? null,
    choices: trialChoices(label, trial),
    chosen: example?.example ?? null,
    choose: chosen => {
      asked.current++;
      update({ chosen, sending: false, outcome: null, refusal: null });
    },
    request: example && requestText(example.request),
    sending: state.sending,
    send: () => {
      if (!example || operation === null) {
        return;
      }
      const thisAsk = ++asked.current;
      update({ sending: true, outcome: null, refusal: null });
      tryOnMock(api, name, operation, example).then(
        outcome => thisAsk === asked.current && update({ sending: false, outcome }),
        error => thisAsk === asked.current && update({ sending: false, refusal: refusalOf(error) }));
    },
    answer: state.outcome && state.outcome !== 'unreachable' ? trialAnswer(label, state.outcome) : null,
    unreachable: state.outcome === 'unreachable' ? label('ui.operations.try.unreachable') : null,
    refusal: state.refusal && refusalText(labels, state.refusal)
  };
}

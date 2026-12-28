// The ViewModel of the panel « Essayer » of an operation (EP-001-S08, FR-104, FR-105): its one target, the address of the
// mock of the API, shown as text; the reviewed examples whose request Foundry kept, the first chosen by default; the
// values of the request of the example chosen, which the person changes (P1.5), each with what the contract expects in its place,
// without stopping the trial; the request as it leaves; « Essayer » sends it through Foundry, then the answer of the mock as it is,
// its status and its body, or « mock injoignable » and nothing else. No other target can be written.
// A refusal of Foundry is said in the panel, which leaves the page as it is. An answer that arrives after another example
// was chosen, a value changed, or after the panel closed, is dropped.
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import type { OperationPage, OperationTrial } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Labels } from '../../../shared/kernel/labels';
import type { OperationsGateway } from '../../application/OperationsGateway';
import { requestText, trialChoices, tryOnMock, type TrialChoice, type TrialOutcome } from '../../application/tryOnMock';
import { changesOf, departureOf, requestWith, trialFields, valueIn, type TrialEdits, type TrialField, type TrialPlace } from '../../application/trialValues';

export type TryOnMockViewModelInput = {
  api: Pick<OperationsGateway, 'tryExample'>;
  // The API and the operation whose page is open, as the page names them.
  name: string;
  operation: string;
  trial: OperationTrial;
  // What the contract says of its request.
  contract: Pick<OperationPage, 'key' | 'fields'>;
  labels: Labels;
  onClose: () => void;
};

// The answer of the mock as the panel shows it: « statut 201 », its media type and its body, as they came.
export type ShownAnswer = { status: string; mediaType: string; body: string };

// A value of the request to change, under its name, in one line or several, with what the contract expects in its place when it departs from it.
export type TrialValue = { id: string; name: string; value: string; several: boolean; departure: string | null };
export type TrialValues = { place: TrialPlace; title: string; values: TrialValue[] };

// A whole body, or a text whose line breaks a field of one line would lose.
const isSeveralLines = (field: TrialField) => (field.place === 'body' && !field.scalar) || /[\r\n]/.test(field.written);
const PLACES: TrialPlace[] = ['path', 'query', 'body'];

export type TryOnMockViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  target: string;
  choices: TrialChoice[];
  chosen: string | null;
  // The values of the request of the example chosen, by their place in it, and whether one is changed.
  values: TrialValues[];
  changed: boolean;
  change: (id: string, value: string) => void;
  reset: () => void;
  // The request as it is sent.
  request: string | null;
  sending: boolean;
  answer: ShownAnswer | null;
  unreachable: boolean;
  refusal: string | null;
  choose: (example: string) => void;
  send: () => void;
  close: () => void;
};

export function useTryOnMockViewModel({ api, name, operation, trial, contract, labels, onClose }: TryOnMockViewModelInput): TryOnMockViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [chosen, setChosen] = useState<string | null>(trial.examples[0]?.example ?? null);
  const [edits, setEdits] = useState<TrialEdits>({});
  const [sending, setSending] = useState(false);
  const [outcome, setOutcome] = useState<TrialOutcome | null>(null);
  const [refusal, setRefusal] = useState<string | null>(null);
  // Each trial asked: choosing another example, or closing the panel, closes the one before.
  const trying = useRef(0);

  useEffect(() => () => {
    trying.current++;
  }, []);

  const example = trial.examples.find(offered => offered.example === chosen) ?? null;
  const fields = useMemo(() => (example ? trialFields(contract.key, example.request, contract.fields) : []), [example, contract]);
  const changes = example && changesOf(example.request, fields, edits);

  // What was answered to another request is no answer to this one.
  const startAgain = () => {
    trying.current++;
    setOutcome(null);
    setRefusal(null);
    setSending(false);
  };
  // Two values of one name, a parameter given twice, are told apart by their rank.
  const nameOf = (field: TrialField) => {
    const same = fields.filter(other => other.place === field.place && other.name === field.name);
    const name = field.name || label('ui.operations.try.wholeBody');
    return same.length > 1 ? label('ui.operations.try.repeated', name, same.indexOf(field) + 1) : name;
  };
  return {
    label,
    target: trial.target,
    choices: trialChoices(label, trial),
    chosen: example?.example ?? null,
    values: PLACES.map(place => ({
      place,
      title: label(`ui.operations.try.group.${place}`),
      values: fields.filter(field => field.place === place).map(field => ({
        id: field.id, name: nameOf(field), value: valueIn(edits, field), several: isSeveralLines(field), departure: departureOf(label, field, edits)
      }))
    })).filter(({ values }) => values.length > 0),
    changed: changes !== null,
    change: (id, value) => {
      startAgain();
      setEdits(written => ({ ...written, [id]: value }));
    },
    reset: () => {
      startAgain();
      setEdits({});
    },
    request: example && requestText(requestWith(contract.key, example.request, changes)),
    sending,
    answer: outcome?.kind === 'answer'
      ? { status: label('ui.operations.try.status', outcome.status), mediaType: outcome.mediaType, body: outcome.body }
      : null,
    unreachable: outcome?.kind === 'unreachable',
    refusal,
    choose: picked => {
      startAgain();
      setChosen(picked);
      setEdits({});
    },
    send: () => {
      if (!example) {
        return;
      }
      const thisTrial = ++trying.current;
      setSending(true);
      setOutcome(null);
      setRefusal(null);
      tryOnMock(api, name, operation, example.example, changes).then(answered => {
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

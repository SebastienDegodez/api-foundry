// The trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105) as pure functions and one call: the
// examples a person reviewed that pre-fill it, the request of the one chosen as it is sent, read only, and the answer of
// the mock as it is, whatever its status. Foundry sends the request to the mock and nowhere else: the page names the API,
// the operation and the example, never an address nor a body.
import type { MockAnswer, OperationTrial, TrialRequest } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { OperationsGateway } from './OperationsGateway';
import { exampleKindText } from './operations';

// Asks Foundry to send the request of the example to the mock of the API: its answer as it is, or 'unreachable'.
export function tryOnMock(gateway: Pick<OperationsGateway, 'tryExample'>, name: string, operation: string, example: string): Promise<MockAnswer | 'unreachable'> {
  return gateway.tryExample(name, operation, example);
}

// The request of an example as it is sent: « POST /refunds?mode=full », one line per header, then its body after a
// blank line; nothing after the first line for a request without header nor body.
export function requestText(request: TrialRequest): string {
  const target = `${request.method} ${request.path}${request.query ? `?${request.query}` : ''}`;
  const headers = Object.entries(request.headers).map(([name, value]) => `${name}: ${value}`);
  const body = request.body === null ? [] : ['', request.body];
  return [target, ...headers, ...body].join('\n');
}

// An example the trial offers: its name, « nominal » or « erreur 422 », and whether it is the one chosen.
export type TrialChoice = { key: string; name: string; kind: string; chosen: boolean };

export function trialChoices(label: Label, trial: OperationTrial, chosen: string | null): TrialChoice[] {
  return trial.examples.map(example => ({ key: example.example, name: example.example, kind: exampleKindText(label, example), chosen: example.example === chosen }));
}

// The answer of the mock as the panel writes it: « Statut 422 », its media type, its body as it is (none when the mock
// sent none, never an invented one), and whether its status is not a success, for its colour only.
export type AnswerLines = { status: string; mediaType: string | null; body: string | null; failed: boolean };

const SUCCESS = 200;
const REDIRECTION = 300;

export function answerLines(label: Label, answer: MockAnswer): AnswerLines {
  return {
    status: label('ui.operations.try.status', answer.status),
    mediaType: answer.mediaType,
    body: answer.body === '' ? null : answer.body,
    failed: answer.status < SUCCESS || answer.status >= REDIRECTION
  };
}

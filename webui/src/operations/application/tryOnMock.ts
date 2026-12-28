// The trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105) as pure functions: the mock is the only
// target, the request of a reviewed example is sent as it is, or with the values the person changed (P1.5), through Foundry, which
// relays it to the mock and nowhere else; the answer of the mock is shown as it is, whatever its status, or « mock injoignable » and nothing
// else. The panel makes up no answer.
import type { ExampleRequest, OperationTrial, TrialChanges, TryableExample } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { OperationsGateway } from './OperationsGateway';

// What the trial gave: the answer of the mock, as it is, or the mock out of reach.
export type TrialOutcome = { kind: 'answer'; status: number; mediaType: string; body: string } | { kind: 'unreachable' };

// Sends the request of the example to the mock of the API, through Foundry.
export async function tryOnMock(gateway: Pick<OperationsGateway, 'tryExample'>, name: string, operation: string, example: string, changes: TrialChanges | null = null): Promise<TrialOutcome> {
  const answer = await gateway.tryExample(name, operation, example, ...(changes ? [changes] : []));
  return answer === 'unreachable' ? { kind: 'unreachable' } : { kind: 'answer', status: answer.status, mediaType: answer.mediaType, body: answer.body };
}

// An example offered for the trial: its name, and « nominal » or « erreur 422 » as the page writes it.
export type TrialChoice = { name: string; kind: string };

function kindText(label: Label, example: TryableExample): string {
  if (example.kind === 'nominal') {
    return label('ui.operations.examples.nominal');
  }
  return example.status ? label('ui.operations.examples.error', example.status) : label('ui.operations.examples.errorUnknown');
}

// The examples the trial offers, in Foundry's order: the reviewed ones whose request the last pass kept, never another.
export function trialChoices(label: Label, trial: OperationTrial): TrialChoice[] {
  return trial.examples.map(example => ({ name: example.example, kind: kindText(label, example) }));
}

// The request the panel sends, as it shows it: « POST /refunds?mode=full », each header it declares
// (« Content-Type: application/json »), then a blank line and its body, as they leave.
export function requestText(request: ExampleRequest): string {
  const target = `${request.method} ${request.path}${request.query ? `?${request.query}` : ''}`;
  const headers = Object.entries(request.headers).map(([name, value]) => `${name}: ${value}`);
  return [target, ...headers, ...(request.body ? ['', request.body] : [])].join('\n');
}

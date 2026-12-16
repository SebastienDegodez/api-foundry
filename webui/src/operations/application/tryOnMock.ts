// The trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105) as pure functions, and its use case: the
// one target, the address of the mock; the examples offered, the reviewed ones whose request the last pass kept, the one
// chosen the first by default; its request written as an HTTP request, read only; then the answer of the mock as it is,
// whatever its status, or « mock injoignable » and no answer. The browser never calls the mock and sends nothing of the
// request: Foundry relays the example it names to the mock of the API, the only target.
import type { ExampleRequest, MockAnswer, OperationTrial, TryableExample } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { OperationsGateway } from './OperationsGateway';
import { exampleKindText } from './operations';

// An example offered for the trial: its name, and its name with its kind as the list writes it.
export type TrialChoice = { name: string; text: string };

export function trialChoices(label: Label, trial: OperationTrial | null): TrialChoice[] {
  return (trial?.examples ?? []).map(example => ({ name: example.example, text: label('ui.operations.try.choice', example.example, exampleKindText(label, example)) }));
}

// The example chosen, the first offered when none is, or one no longer offered; none when none is offered.
export function chosenExample(trial: OperationTrial | null, chosen: string | null): TryableExample | null {
  const examples = trial?.examples ?? [];
  return examples.find(example => example.example === chosen) ?? examples[0] ?? null;
}

// The request of an example as HTTP writes it: its verb and its path with its query, its headers, then its body; never a field.
export function requestText(request: ExampleRequest): string {
  const target = request.query ? `${request.path}?${request.query}` : request.path;
  const head = [`${request.method} ${target}`, ...Object.entries(request.headers).map(([name, value]) => `${name}: ${value}`)].join('\n');
  return request.body ? `${head}\n\n${request.body}` : head;
}

// The answer of the mock as the panel writes it: its status, with its media type when the mock gave one, and its body as it is.
export type TrialAnswer = { status: string; body: string };

export function trialAnswer(label: Label, answer: MockAnswer): TrialAnswer {
  const status = answer.mediaType
    ? label('ui.operations.try.answerTyped', answer.status, answer.mediaType)
    : label('ui.operations.try.answer', answer.status);
  return { status, body: answer.body };
}

// Sends the example chosen of an operation to the mock of its API, through Foundry: the answer of the mock, or 'unreachable'.
export function tryOnMock(gateway: Pick<OperationsGateway, 'tryExample'>, name: string, operation: string, example: TryableExample): Promise<MockAnswer | 'unreachable'> {
  return gateway.tryExample(name, operation, example.example);
}

// The mock of a method of a gRPC service as the person reads it (FR-104, FR-105): the examples Microcks holds, each with its message, its
// response or its error, and what the mock answers to this very message; and where the mock answers, which the administrator of Foundry gives:
// without it, the page names the setting to fill, and its commands read the address in a variable.
import type { GrpcExample, GrpcMethodPage, GrpcMock } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { CopiedText } from './copiedText';
import { indentedJson } from './jsonScalars';
import { leftOutText, standingText, type MockExamplesView, type MockExampleView } from './mockExamples';

export type GrpcAddressView = {
  // How the mock answers there, or that the address is missing.
  text: string;
  address: string | null;
  // What to do before running a command that has no address; none when there is none to run.
  help: string | null;
};

function exampleView(label: Label, example: GrpcExample, index: number): MockExampleView {
  const text = (name: string, written: string | null, title = label(`ui.grpc.examples.${name}`)): CopiedText[] => (
    written ? [{ key: `example-${name}`, title, copy: label(`ui.grpc.examples.copy.${name}`), text: written }] : []
  );
  // An error without text: its status is said beside what the mock answers.
  const silent = example.error !== null && !example.response;
  return {
    key: String(index),
    name: example.name,
    reviewed: example.reviewed,
    standing: standingText(label, example.reviewed),
    answer: [label(`ui.grpc.answered.${example.answered}`, ...(example.given === null ? [] : [example.given])), ...(silent ? [label('ui.grpc.examples.error.none', example.error)] : [])].join(' '),
    answered: example.answered === 'itself' || example.answered === 'untold',
    texts: [
      ...text('request', indentedJson(example.request)),
      ...(example.error === null ? text('response', indentedJson(example.response)) : text('error', example.response, label('ui.grpc.examples.error', example.error))),
      ...text('command', example.command)
    ],
    microcksUrl: example.microcksUrl
  };
}

function dispatchNote(label: Label, { dispatch, compared, examples, leftOut }: GrpcMock): string {
  if (examples.length + leftOut === 0) {
    return label('ui.grpc.examples.none');
  }
  return label(`ui.grpc.dispatch.${dispatch}`, ...(compared.length > 0 ? [compared.join(', ')] : []));
}

export function grpcMockView(label: Label, mock: GrpcMock | null): MockExamplesView {
  if (!mock) {
    return { examples: [], notes: [label('ui.grpc.examples.awaited')], leftOut: null };
  }
  const { examples, leftOut } = mock;
  return {
    examples: examples.map((example, index) => exampleView(label, example, index)),
    notes: [dispatchNote(label, mock)],
    leftOut: leftOutText(label, leftOut)
  };
}

export function grpcAddressView(label: Label, { mockAddress, mock, detail }: GrpcMethodPage): GrpcAddressView {
  if (mockAddress) {
    return { text: label(mockAddress.tls ? 'ui.grpc.address.tls' : 'ui.grpc.address.known'), address: mockAddress.address, help: null };
  }
  const copied = Boolean(detail?.call?.command) || (mock?.examples.some(example => example.command) ?? false);
  return { text: label('ui.grpc.address.unknown'), address: null, help: copied ? label('ui.grpc.address.variable') : null };
}

// The methods of a gRPC service as the person reads them (FR-101, FR-103, FR-105): each with its streams, then one of them, the messages it
// takes and gives, each field with its number, its type and what the contract says of it, what the mock of Microcks serves of its streams,
// and the call to copy. A message that comes back to itself stops at its name: the person chooses the message to read. What the contract
// misses is said, and no field stands in its place.
import type { FieldRow } from '../../shared/kernel/answers';
import type { GrpcEnumeration, GrpcField, GrpcFlow, GrpcMessage, GrpcMethodPage, GrpcMethods, GrpcStreams } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { CopiedText } from './copiedText';
import { grpcAddressView, grpcMockView, type GrpcAddressView } from './grpcMock';
import type { MockExamplesView } from './mockExamples';

export type MethodLine = { method: string; description: string | null; deprecated: boolean; stream: string | null };
export type GrpcMethodsView = {
  // Why no description is shown; none when Foundry read the contract.
  note: string | null;
  description: string | null;
  deprecated: string | null;
  lines: MethodLine[];
  // The files its .proto file imports, directly or through another, which the download does not hold.
  imports: string[];
};
export type GrpcMessageView = { key: string; name: string; description: string | null; deprecated: string | null; rows: FieldRow[]; leftOut: string | null; reserved: string | null };
export type GrpcFlowView = {
  title: string;
  type: string;
  // Why no field is shown: the type is one Google gives, or the contract misses it; none when it is a message.
  note: string | null;
  choices: GrpcMessageView[];
  leftOut: string | null;
};
export type GrpcValuesView = { key: string; name: string; description: string | null; rows: { number: number; name: string; meaning: FieldRow['meaning'] }[] };
export type GrpcMethodView = {
  // What stands for the method when Foundry could not read it.
  note: string | null;
  read: GrpcReadMethod | null;
  // Where its mock answers, and its examples, none while Foundry knows neither them nor the method.
  address: GrpcAddressView;
  mock: MockExamplesView | null;
};
export type GrpcReadMethod = {
  description: string | null;
  deprecated: string | null;
  stream: string;
  // What the mock serves of it.
  mock: string;
  sent: GrpcFlowView;
  received: GrpcFlowView;
  enumerations: GrpcValuesView[];
  // The command, then its message; none without an example.
  call: CopiedText[];
  callNotes: string[];
  missingFiles: string[];
};

const readingNote = (label: Label, { reading }: Pick<GrpcMethods, 'reading'>) => (reading === 'read' ? null : label(`ui.grpc.reading.${reading}`));
const leftOut = (label: Label, what: 'fields' | 'messages', count: number) => (count > 0 ? label(`ui.grpc.leftOut.${what}`, count) : null);
const deprecatedText = (label: Label, what: 'service' | 'method' | 'message', deprecated: boolean) => (deprecated ? label(`ui.grpc.${what}.deprecated`) : null);
const meaning = (label: Label, { deprecated, description }: Pick<GrpcField, 'deprecated' | 'description'>, values: string[] = []): FieldRow['meaning'] =>
  ({ deprecated: deprecated ? label('ui.operations.meaning.deprecated') : null, description, values });

// « Un message envoyé, un message reçu », or the direction of its stream.
function streamText(label: Label, { sent, received }: GrpcStreams): string {
  if (sent && received) {
    return label('ui.grpc.stream.both');
  }
  if (sent) {
    return label('ui.grpc.stream.sent');
  }
  return label(received ? 'ui.grpc.stream.received' : 'ui.grpc.stream.none');
}

const row = (label: Label, field: GrpcField): FieldRow => ({
  number: field.number,
  name: field.name,
  type: field.type,
  rule: label(`ui.grpc.rule.${field.label}`, field.key ?? field.choice ?? ''),
  meaning: meaning(label, field, field.kind === 'missing' ? [label('ui.grpc.type.missing')] : [])
});

const messageView = (label: Label, message: GrpcMessage): GrpcMessageView => ({
  key: message.name,
  name: message.name,
  description: message.description,
  deprecated: deprecatedText(label, 'message', message.deprecated),
  rows: message.fields.map(field => row(label, field)),
  leftOut: leftOut(label, 'fields', message.leftOut),
  reserved: message.reserved.length > 0 ? label('ui.grpc.reserved', message.reserved.join(', ')) : null
});

const flowView = (label: Label, title: 'sent' | 'received', flow: GrpcFlow): GrpcFlowView => ({
  title: label(`ui.grpc.${title}${flow.streamed ? '.stream' : ''}`),
  type: flow.type,
  note: flow.kind === 'message' ? null : label(`ui.grpc.${flow.kind}`, flow.type),
  choices: flow.messages.map(message => messageView(label, message)),
  leftOut: leftOut(label, 'messages', flow.leftOut)
});

const valuesView = (label: Label, enumeration: GrpcEnumeration): GrpcValuesView => ({
  key: enumeration.name,
  name: enumeration.name,
  description: enumeration.description,
  rows: enumeration.values.map(value => ({ number: value.number, name: value.name, meaning: meaning(label, value) }))
});

export const grpcMethodsView = (label: Label, page: GrpcMethods): GrpcMethodsView => ({
  note: readingNote(label, page),
  description: page.description,
  deprecated: deprecatedText(label, 'service', page.deprecated),
  lines: page.methods.map(({ method, description, deprecated, streams }) => ({ method, description, deprecated, stream: streams && streamText(label, streams) })),
  imports: page.imports
});

// What to know before copying the call: its command when there is one, why there is none otherwise.
const callNotes = (label: Label, { command }: { command: string | null }, streamed: boolean) => (
  command ? [label('ui.grpc.call.text'), ...(streamed ? [label('ui.grpc.call.stream')] : [])] : [label('ui.grpc.call.empty')]
);

function readMethod(label: Label, detail: NonNullable<GrpcMethodPage['detail']>): GrpcReadMethod {
  const { call, sent, received } = detail;
  const text = (key: 'command' | 'message', written: string): CopiedText => ({ key, title: label(`ui.grpc.call.${key}`), copy: label(`ui.grpc.call.copy.${key}`), text: written });
  const notes = call ? callNotes(label, call, sent.streamed) : [label('ui.grpc.call.none')];
  return {
    description: detail.description,
    deprecated: deprecatedText(label, 'method', detail.deprecated),
    stream: streamText(label, { sent: sent.streamed, received: received.streamed }),
    mock: label(`ui.grpc.mock.${detail.mock}`),
    sent: flowView(label, 'sent', sent),
    received: flowView(label, 'received', received),
    enumerations: detail.enumerations.map(enumeration => valuesView(label, enumeration)),
    call: call ? [...(call.command ? [text('command', call.command)] : []), text('message', call.message)] : [],
    callNotes: notes,
    missingFiles: detail.missingFiles
  };
}

export const grpcMethodView = (label: Label, page: GrpcMethodPage): GrpcMethodView => ({
  note: page.detail ? null : readingNote(label, page),
  read: page.detail && readMethod(label, page.detail),
  address: grpcAddressView(label, page),
  mock: page.detail || page.mock ? grpcMockView(label, page.mock) : null
});

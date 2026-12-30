import { describe, expect, it } from 'vitest';
import type { GrpcField, GrpcFlow, GrpcMethodPage } from '../../shared/kernel/foundry';
import { aGrpcDetail, aGrpcExample, aGrpcField, aGrpcMethod, someGrpcMethods } from '../../testing/fakeFoundryApi';
import { grpcMethodsView, grpcMethodView } from './grpc';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ').trim();
const read = (detail: Partial<NonNullable<GrpcMethodPage['detail']>>) => grpcMethodView(label, aGrpcMethod({ detail: aGrpcDetail(detail) })).read!;
const flow = (overrides: Partial<GrpcFlow>): GrpcFlow => ({ ...aGrpcDetail().sent, ...overrides });
const rowOf = (field: Partial<GrpcField>) => read({ sent: flow({ messages: [{ name: 'M', description: null, deprecated: false, fields: [aGrpcField(3, 'x', 'T', field)], leftOut: 0, reserved: [] }] }) }).sent.choices[0]!.rows[0];

describe('grpcMethodsView', () => {
  it('lists each method with its stream, and says nothing of one the contract does not describe', () => {
    const page = someGrpcMethods({ deprecated: true, imports: ['acme/common/v1/money.proto'] });
    const view = grpcMethodsView(label, { ...page, methods: [...page.methods, { method: 'Gone', description: null, deprecated: false, streams: null }] });
    expect(view).toEqual({
      note: null, description: 'Rembourse les paiements', deprecated: 'ui.grpc.service.deprecated', imports: ['acme/common/v1/money.proto'],
      lines: [
        { method: 'CreateRefund', description: 'Rembourse un paiement', deprecated: false, stream: 'ui.grpc.stream.none' },
        { method: 'WatchRefunds', description: null, deprecated: true, stream: 'ui.grpc.stream.received' },
        { method: 'Gone', description: null, deprecated: false, stream: null }
      ]
    });
  });

  it('says why Foundry read no contract, and keeps the methods', () => {
    const view = grpcMethodsView(label, someGrpcMethods({ reading: 'unreadable' }));
    expect([view.note, view.deprecated, view.lines.length]).toEqual(['ui.grpc.reading.unreadable', null, 2]);
  });
});

describe('grpcMethodView', () => {
  it('shows the message on each side, what the mock serves, and the command before its message', () => {
    const view = read({});
    expect(view).toMatchObject({
      description: 'Rembourse un paiement', deprecated: null, stream: 'ui.grpc.stream.none', mock: 'ui.grpc.mock.whole',
      sent: { title: 'ui.grpc.sent', type: 'RefundRequest', note: null, leftOut: null }, received: { title: 'ui.grpc.received', type: 'RefundReply' },
      callNotes: ['ui.grpc.call.text'], missingFiles: []
    });
    expect(view.sent.choices).toEqual([{
      key: 'RefundRequest', name: 'RefundRequest', description: null, deprecated: null, leftOut: null, reserved: null,
      rows: [{ number: 1, name: 'payment_id', type: 'string', rule: 'ui.grpc.rule.singular', meaning: { deprecated: null, description: null, values: [] } }]
    }]);
    expect(view.call.map(text => [text.key, text.title, text.copy])).toEqual([
      ['command', 'ui.grpc.call.command', 'ui.grpc.call.copy.command'], ['message', 'ui.grpc.call.message', 'ui.grpc.call.copy.message']
    ]);
  });

  it.each([
    [{ label: 'repeated' }, 'ui.grpc.rule.repeated'], [{ label: 'map', key: 'string' }, 'ui.grpc.rule.map string'], [{ label: 'oneOf', choice: 'method' }, 'ui.grpc.rule.oneOf method']
  ] as [Partial<GrpcField>, string][])('says how many times a field is given: %o', (field, rule) => {
    expect(rowOf(field)?.rule).toBe(rule);
  });

  it('says what the contract says of a field, and that its type is missing', () => {
    expect(rowOf({ kind: 'missing', deprecated: true, description: 'Le montant' })?.meaning).toEqual({ deprecated: 'ui.operations.meaning.deprecated', description: 'Le montant', values: ['ui.grpc.type.missing'] });
  });

  it('counts what it does not show, and names what a message no longer uses', () => {
    const messages = [{ name: 'M', description: 'Dit', deprecated: true, fields: [], leftOut: 4, reserved: ['4 to 6', 'legacy_code'] }];
    const { sent } = read({ sent: flow({ messages, leftOut: 2 }) });
    expect(sent.leftOut).toBe('ui.grpc.leftOut.messages 2');
    expect(sent.choices[0]).toMatchObject({ description: 'Dit', deprecated: 'ui.grpc.message.deprecated', leftOut: 'ui.grpc.leftOut.fields 4', reserved: 'ui.grpc.reserved 4 to 6, legacy_code' });
  });

  it.each([
    [false, true, 'ui.grpc.stream.received', ['ui.grpc.call.text']],
    [true, false, 'ui.grpc.stream.sent', ['ui.grpc.call.text', 'ui.grpc.call.stream']],
    [true, true, 'ui.grpc.stream.both', ['ui.grpc.call.text', 'ui.grpc.call.stream']]
  ])('says the direction of a stream (sent %s, received %s)', (sent, received, stream, callNotes) => {
    const view = read({ sent: flow({ streamed: sent }), received: flow({ streamed: received }) });
    expect([view.stream, view.callNotes, view.sent.title, view.received.title]).toEqual([
      stream, callNotes, sent ? 'ui.grpc.sent.stream' : 'ui.grpc.sent', received ? 'ui.grpc.received.stream' : 'ui.grpc.received'
    ]);
  });

  it.each(['wellKnown', 'missing'] as const)('says why a %s type has no field to show', kind => {
    expect(read({ sent: flow({ type: 'google.protobuf.Empty', kind, messages: [] }) }).sent).toMatchObject({ note: `ui.grpc.${kind} google.protobuf.Empty`, choices: [] });
  });

  it('gives no command without example, and the files the contract misses', () => {
    const view = read({ call: null, deprecated: true, missingFiles: ['acme/common/v1/money.proto'] });
    expect([view.call, view.callNotes, view.deprecated, view.missingFiles]).toEqual([[], ['ui.grpc.call.none'], 'ui.grpc.method.deprecated', ['acme/common/v1/money.proto']]);
  });

  it('keeps the message of a call whose mock has nothing to answer, and says why it has no command', () => {
    const view = read({ sent: flow({ streamed: true }), call: { message: '{}', command: null } });
    expect([view.call.map(text => text.key), view.callNotes]).toEqual([['message'], ['ui.grpc.call.empty']]);
  });

  it('gives the examples of the mock and its address, even when the contract is unreadable', () => {
    const mock = { dispatch: 'untold' as const, compared: [], examples: [aGrpcExample()], leftOut: 0 };
    const view = grpcMethodView(label, aGrpcMethod({ reading: 'unreadable', detail: null, mock, mockAddress: { address: 'mocks:9090', tls: false } }));
    expect([view.note, view.mock?.examples.length, view.address.address]).toEqual(['ui.grpc.reading.unreadable', 1, 'mocks:9090']);
    expect(grpcMethodView(label, aGrpcMethod()).mock?.notes).toEqual(['ui.grpc.examples.awaited']);
  });

  it('lists the values of an enumeration with their number', () => {
    const { enumerations } = read({ enumerations: [{ name: 'Status', description: 'Où il en est', deprecated: false, values: [{ number: 1, name: 'DONE', description: 'Remboursé', deprecated: true }] }] });
    expect(enumerations).toEqual([{ key: 'Status', name: 'Status', description: 'Où il en est', rows: [{ number: 1, name: 'DONE', meaning: { deprecated: 'ui.operations.meaning.deprecated', description: 'Remboursé', values: [] } }] }]);
  });

  it.each(['awaited', 'unreadable', 'undescribed', 'tooLarge'] as const)('says why the method is not shown: %s', reading => {
    expect(grpcMethodView(label, aGrpcMethod({ reading, detail: null }))).toMatchObject({ note: `ui.grpc.reading.${reading}`, read: null, mock: null });
  });
});

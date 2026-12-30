import { describe, expect, it } from 'vitest';
import type { GrpcMock } from '../../shared/kernel/foundry';
import { aGrpcDetail, aGrpcExample, aGrpcMethod } from '../../testing/fakeFoundryApi';
import { grpcAddressView, grpcMockView } from './grpcMock';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const aMock = (overrides: Partial<GrpcMock> = {}): GrpcMock => ({ dispatch: 'same', compared: [], examples: [aGrpcExample()], leftOut: 0, ...overrides });

describe('grpcMockView', () => {
  it('gives the texts of an example, each to copy, the JSON indented', () => {
    const view = grpcMockView(label, aMock({ dispatch: 'fields', compared: ['id', 'page'], examples: [aGrpcExample({ microcksUrl: 'https://microcks' })] }));
    expect(view).toMatchObject({ notes: ['ui.grpc.dispatch.fields id, page'], leftOut: null });
    const [example] = view.examples;
    expect(example).toMatchObject({ key: '0', name: 'un remboursement', reviewed: false, standing: 'ui.channels.examples.notReviewed', answer: 'ui.grpc.answered.itself', answered: true, microcksUrl: 'https://microcks' });
    expect(example!.texts.map(text => [text.key, text.title, text.copy])).toEqual(['request', 'response', 'command'].map(
      name => [`example-${name}`, `ui.grpc.examples.${name}`, `ui.grpc.examples.copy.${name}`]
    ));
    expect(example!.texts[0]!.text).toBe('{\n  "payment_id": "PAY-1"\n}');
    expect(example!.texts[1]!.text).toBe('{\n  "refund_id": "REF-1"\n}');
  });

  it.each([
    ['another', 'le premier', 'ui.grpc.answered.another le premier', false],
    ['failed', null, 'ui.grpc.answered.failed', false],
    ['unsent', null, 'ui.grpc.answered.unsent', false],
    ['untold', null, 'ui.grpc.answered.untold', true]
  ] as const)('says of a request that the mock answers %s, without a command it does not have', (answered, given, said, sure) => {
    const [view] = grpcMockView(label, aMock({ examples: [aGrpcExample({ answered, given, command: null, reviewed: true, request: 'pas du JSON' })] })).examples;
    expect([view!.answer, view!.answered, view!.standing]).toEqual([said, sure, 'ui.channels.examples.reviewed']);
    expect(view!.texts.map(text => [text.key, text.text])).toEqual([['example-request', 'pas du JSON'], ['example-response', '{\n  "refund_id": "REF-1"\n}']]);
  });

  it('says the status of an error beside its text, or without it', () => {
    const [told, silent] = grpcMockView(label, aMock({ examples: [aGrpcExample({ error: 'NOT_FOUND', response: 'Inconnu' }), aGrpcExample({ error: 'NOT_FOUND', response: '' })] })).examples;
    expect(told!.texts[1]).toEqual({ key: 'example-error', title: 'ui.grpc.examples.error NOT_FOUND', copy: 'ui.grpc.examples.copy.error', text: 'Inconnu' });
    expect(told!.answer).toBe('ui.grpc.answered.itself');
    expect([silent!.answer, silent!.texts.map(text => text.key)]).toEqual(['ui.grpc.answered.itself ui.grpc.examples.error.none NOT_FOUND', ['example-request', 'example-command']]);
  });

  it('keeps apart two examples of the same name, and counts those not shown', () => {
    const view = grpcMockView(label, aMock({ dispatch: 'untold', examples: [aGrpcExample(), aGrpcExample()], leftOut: 1 }));
    expect([view.examples.map(example => example.key), view.notes, view.leftOut]).toEqual([['0', '1'], ['ui.grpc.dispatch.untold'], 'ui.channels.examples.leftOut.one']);
  });

  it('says that the mock has nothing to answer, but not of examples it does not show', () => {
    expect(grpcMockView(label, aMock({ examples: [] }))).toEqual({ examples: [], notes: ['ui.grpc.examples.none'], leftOut: null });
    expect(grpcMockView(label, aMock({ examples: [], leftOut: 2 }))).toEqual({ examples: [], notes: ['ui.grpc.dispatch.same'], leftOut: 'ui.channels.examples.leftOut.many 2' });
  });

  it('says that the next pass reads the examples of a catalogue kept before', () => {
    expect(grpcMockView(label, null)).toEqual({ examples: [], notes: ['ui.grpc.examples.awaited'], leftOut: null });
  });
});

describe('grpcAddressView', () => {
  it.each([[false, 'ui.grpc.address.known'], [true, 'ui.grpc.address.tls']])('gives the address of the mock, in TLS %s', (tls, text) => {
    expect(grpcAddressView(label, aGrpcMethod({ mockAddress: { address: 'mocks.acme.test:9090', tls } }))).toEqual({ text, address: 'mocks.acme.test:9090', help: null });
  });

  it('says that the address is missing, and what a command needs when there is one', () => {
    const help = (page: Parameters<typeof aGrpcMethod>[0]) => grpcAddressView(label, aGrpcMethod(page)).help;
    const [call, none] = [aGrpcDetail(), aGrpcDetail({ call: null })];
    expect(grpcAddressView(label, aGrpcMethod({ detail: call }))).toEqual({ text: 'ui.grpc.address.unknown', address: null, help: 'ui.grpc.address.variable' });
    expect(help({ detail: none })).toBeNull();
    expect(help({ detail: none, mock: aMock({ examples: [aGrpcExample({ command: null })] }) })).toBeNull();
    expect(help({ detail: null, mock: aMock() })).toBe('ui.grpc.address.variable');
  });
});

import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { GrpcMethodPage } from '../../../shared/kernel/foundry';
import { aGrpcDetail, aGrpcExample, aGrpcField, aGrpcMethod, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { GrpcMethodScreen } from '../GrpcMethodScreen/GrpcMethodScreen';

afterEach(cleanup);

const LABELS = { 'ui.grpc.fieldsOf': 'Champs de {0}', 'ui.grpc.valuesOf': 'Valeurs de {0}', 'ui.grpc.wellKnown': '{0} de Google' };
const shown = async (page: GrpcMethodPage) => {
  const copyText = vi.fn(async () => undefined);
  render(<GrpcMethodScreen api={fakeFoundryApi({ grpcMethod: async () => page })} name="s" method="m" labels={LABELS} onRefusal={vi.fn()} copyText={copyText} />);
  await waitFor(() => expect(document.body.textContent).not.toBe(''));
  return copyText;
};
const message = (name: string, field: string, reserved: string[] = []) => ({ name, description: `Dit ${name}`, deprecated: false, fields: field ? [aGrpcField(7, field, 'string')] : [], leftOut: 0, reserved });

describe('GrpcMethodPanel', () => {
  it('shows each side with its fields by their number, what the mock serves, and the call to copy', async () => {
    const status = { name: 'Status', description: null, deprecated: false, values: [] };
    const copyText = await shown(aGrpcMethod({ detail: aGrpcDetail({ enumerations: [status] }) }));
    expect(screen.getByText('Rembourse un paiement')).toBeTruthy();
    expect(within(screen.getByRole('region', { name: 'ui.grpc.sent' })).getByRole('table', { name: 'Champs de RefundRequest' }).textContent).toContain('1payment_idstringui.grpc.rule.singular');
    expect(screen.getByRole('table', { name: 'Champs de RefundReply' })).toBeTruthy();
    expect(screen.getByText('ui.grpc.stream.none')).toBeTruthy();
    expect(screen.getByRole('region', { name: 'ui.grpc.mock.title' }).textContent).toContain('ui.grpc.mock.whole');
    expect(screen.queryByRole('group')).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'ui.grpc.call.copy.command' }));
    await waitFor(() => expect(within(screen.getByRole('figure', { name: 'ui.grpc.call.command' })).getByRole('status').textContent).toBe('ui.grpc.call.copied'));
    expect(copyText).toHaveBeenCalledWith(expect.stringContaining('grpcurl'));
    expect(within(screen.getByRole('figure', { name: 'ui.grpc.call.message' })).getByRole('status').textContent).toBe('');
  });

  it('shows the message and the list of values the person chooses, on their own side', async () => {
    const values = (name: string) => ({ name, description: `Liste ${name}`, deprecated: false, values: [{ number: 0, name: `${name}_NONE`, description: null, deprecated: false }] });
    const second = { ...message('B', '', ['4 to 6']), deprecated: true, leftOut: 3 };
    const flow = { type: 'A', kind: 'message' as const, streamed: false, messages: [message('A', 'a'), second], leftOut: 2 };
    await shown(aGrpcMethod({ detail: aGrpcDetail({ sent: flow, received: flow, enumerations: [values('X'), values('Y')] }) }));
    const sent = within(screen.getByRole('region', { name: 'ui.grpc.sent' }));
    expect(sent.getByText('ui.grpc.leftOut.messages')).toBeTruthy();
    fireEvent.click(sent.getByRole('radio', { name: 'B' }));
    expect(sent.getByText('ui.grpc.noField')).toBeTruthy();
    expect(sent.getByText('ui.grpc.reserved')).toBeTruthy();
    expect(sent.getByText('Dit B')).toBeTruthy();
    expect(sent.getByText('ui.grpc.message.deprecated')).toBeTruthy();
    expect(sent.getByText('ui.grpc.leftOut.fields')).toBeTruthy();
    const received = within(screen.getByRole('region', { name: 'ui.grpc.received' }));
    expect(received.getByRole('table', { name: 'Champs de A' })).toBeTruthy();
    fireEvent.click(received.getByRole('radio', { name: 'B' }));
    expect(received.getByText('ui.grpc.noField')).toBeTruthy();
    const lists = within(screen.getByRole('region', { name: 'ui.grpc.enumerations' }));
    expect(lists.getByRole('table', { name: 'Valeurs de X' }).textContent).toContain('0X_NONE');
    expect(lists.getByText('Liste X')).toBeTruthy();
    fireEvent.click(lists.getByRole('radio', { name: 'Y' }));
    expect(lists.getByRole('table', { name: 'Valeurs de Y' })).toBeTruthy();
  });

  it('says what the contract misses, and gives no command', async () => {
    const missing = { type: 'google.protobuf.Empty', kind: 'wellKnown' as const, streamed: false, messages: [], leftOut: 0 };
    await shown(aGrpcMethod({ detail: aGrpcDetail({ deprecated: true, received: missing, missingFiles: ['acme/common/v1/money.proto'], call: null }) }));
    expect(within(screen.getByRole('region', { name: 'ui.grpc.missing.title' })).getByRole('listitem').textContent).toBe('acme/common/v1/money.proto');
    expect(screen.getByRole('region', { name: 'ui.grpc.received' }).textContent).toContain('google.protobuf.Empty de Google');
    expect(screen.getByText('ui.grpc.method.deprecated')).toBeTruthy();
    expect(screen.getByText('ui.grpc.call.none')).toBeTruthy();
    expect(screen.queryByRole('figure')).toBeNull();
  });

  it('says why Foundry does not show the method', async () => {
    await shown(aGrpcMethod({ reading: 'undescribed', detail: null }));
    expect(screen.getByRole('status').textContent).toBe('ui.grpc.reading.undescribed');
    expect(screen.queryByRole('article')).toBeNull();
  });

  it('shows the example the person chooses with what the mock answers, and forgets the copy of the one before', async () => {
    const mock = { dispatch: 'same' as const, compared: [], examples: [aGrpcExample(), aGrpcExample({ name: 'un autre', answered: 'another', given: 'un remboursement', command: null, reviewed: true })], leftOut: 0 };
    const copyText = await shown(aGrpcMethod({ mock, mockAddress: { address: 'mocks.acme.test:9090', tls: false } }));
    expect(screen.getByRole('region', { name: 'ui.grpc.mock.title' }).textContent).toContain('ui.grpc.address.known mocks.acme.test:9090');
    const examples = within(screen.getByRole('region', { name: 'ui.grpc.examples' }));
    // The one a person reviewed, and the answer that is not the example, stand out.
    const classes = (standing: string, answer: string) => [examples.getByText(standing).className, examples.getByText(answer).className];
    expect(classes('ui.channels.examples.notReviewed', 'ui.grpc.answered.itself')).toEqual(['standing', 'answer']);
    fireEvent.click(examples.getByRole('button', { name: 'ui.grpc.examples.copy.command' }));
    await waitFor(() => expect(within(examples.getByRole('figure', { name: 'ui.grpc.examples.command' })).getByRole('status').textContent).toBe('ui.grpc.call.copied'));
    expect(copyText).toHaveBeenCalledWith(expect.stringContaining('mocks.acme.test:9090'));
    fireEvent.click(examples.getByRole('radio', { name: 'un autre' }));
    expect(classes('ui.channels.examples.reviewed', 'ui.grpc.answered.another')).toEqual(['standing reviewed', 'answer unanswered']);
    expect(examples.queryByRole('figure', { name: 'ui.grpc.examples.command' })).toBeNull();
    fireEvent.click(examples.getByRole('radio', { name: 'un remboursement' }));
    expect(examples.getAllByRole('status').map(status => status.textContent)).toEqual(['', '', '']);
  });

  it('names the setting of a missing address, and keeps the examples beside a contract it could not read', async () => {
    await shown(aGrpcMethod({ reading: 'unreadable', detail: null, mock: { dispatch: 'untold', compared: [], examples: [aGrpcExample()], leftOut: 0 } }));
    expect(screen.getByText('ui.grpc.reading.unreadable')).toBeTruthy();
    expect(screen.getByRole('region', { name: 'ui.grpc.mock.title' }).textContent).toBe('ui.grpc.mock.titleui.grpc.address.unknownui.grpc.address.variable');
    expect(screen.getByRole('region', { name: 'ui.grpc.examples' }).textContent).toContain('un remboursement');
    expect(screen.queryByRole('region', { name: 'ui.grpc.call' })).toBeNull();
  });
});

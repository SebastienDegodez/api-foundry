import { act, cleanup, renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiPage, type Catalogue } from '../../../shared/kernel/foundry';
import { anApiPage, anOperationTrial, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useCliViewModel } from './useCliViewModel';

afterEach(cleanup);

const rest = (name: string) => ({ name, version: '1.0.0', protocol: 'REST', owner: { kind: 'team' as const, teams: ['payments-team'] } });
const catalogue = { apis: [rest('acme-payments'), rest('acme-loyalty')], verifiedAt: null, ageMinutes: null, stale: false, protocols: [], recentChanges: [] } as Catalogue;
const operations = [{ operation: 'refunds.create', key: 'POST /refunds', group: null }, { operation: 'refunds.list', key: 'GET /refunds', group: null }];
const operationPage = (name: string, operation: string): ApiPage => anApiPage({ name, operations, operation: {
  operation, key: 'POST /refunds', group: null, fields: ['paymentId', 'amount', 'currency'].map(name => ({ name, place: 'body', required: true, type: { kind: name === 'amount' ? 'integer' : 'string', items: null, format: null, unit: null }, rules: {} as never })),
  trial: operation === 'refunds.create' ? anOperationTrial() : null } });

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, copyText = vi.fn(async () => undefined)) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ catalogue: async () => catalogue, apiPage: async name => anApiPage({ name, operations }), operationPage: async (name, operation) => operationPage(name, operation), ...overrides });
  return { ...renderHook(() => useCliViewModel({ api, labels: {}, onRefusal, onAgents: vi.fn(), onTokens: vi.fn(), copyText })), onRefusal, copyText };
}

describe('useCliViewModel', () => {
  it('opens on an API and an operation, and copies its command as it is', async () => {
    const { result, copyText } = setup();
    expect(result.current.call).toBe('loading');
    await waitFor(() => expect(result.current.call).toEqual({ command: 'foundry call acme-payments refunds.create --paymentId pay_31Fz9c --amount 4990 --currency EUR', answer: null }));
    expect(result.current.apis).toEqual(['acme-payments', 'acme-loyalty']);
    expect(result.current.operations).toEqual(['refunds.create', 'refunds.list']);

    act(() => result.current.copy());
    await waitFor(() => expect(result.current.copied).toBe('call'));
    expect(copyText).toHaveBeenCalledWith('foundry call acme-payments refunds.create --paymentId pay_31Fz9c --amount 4990 --currency EUR');
  });

  it('follows the API and the operation chosen, says when no example gives a command, and is no longer « copied »', async () => {
    const { result, copyText } = setup();
    await waitFor(() => expect(result.current.call).toHaveProperty('command'));
    act(() => result.current.copy());
    await waitFor(() => expect(result.current.copied).toBe('call'));

    act(() => result.current.chooseOperation('refunds.list'));
    await waitFor(() => expect(result.current.call).toBeNull());
    expect(result.current.copied).toBeNull();
    act(() => result.current.copy());
    expect(copyText).toHaveBeenCalledOnce();

    act(() => result.current.chooseApi('acme-loyalty'));
    await waitFor(() => expect(result.current.call).toHaveProperty('command', 'foundry call acme-loyalty refunds.create --paymentId pay_31Fz9c --amount 4990 --currency EUR'));
  });

  it('copies the command that describes the operation, with or without an example, and says which one was copied (AC-05)', async () => {
    const { result, copyText } = setup();
    expect(result.current.schema).toBeNull();
    act(() => result.current.copySchema());
    expect(copyText).not.toHaveBeenCalled();
    await waitFor(() => expect(result.current.schema).toBe('foundry call acme-payments refunds.create --schema'));

    act(() => result.current.chooseOperation('refunds.list'));
    await waitFor(() => expect(result.current.call).toBeNull());
    act(() => result.current.copySchema());
    await waitFor(() => expect(result.current.copied).toBe('schema'));
    expect(copyText).toHaveBeenCalledExactlyOnceWith('foundry call acme-payments refunds.list --schema');
  });

  it('copies the command that writes the sheets of the API chosen for an agent (P5.4, AC-06)', async () => {
    const { result, copyText } = setup();
    expect(result.current.agentDoc).toBeNull();
    act(() => result.current.copyAgentDoc());
    expect(copyText).not.toHaveBeenCalled();
    await waitFor(() => expect(result.current.agentDoc).toBe('foundry agent-doc acme-payments'));

    act(() => result.current.copyAgentDoc());
    await waitFor(() => expect(result.current.copied).toBe('agentDoc'));
    expect(copyText).toHaveBeenCalledExactlyOnceWith('foundry agent-doc acme-payments');
  });

  it('drops the page of an API left for another one', async () => {
    let answerFirst: (page: ApiPage) => void = () => undefined;
    const first = new Promise<ApiPage>(resolve => { answerFirst = resolve; });
    const { result } = setup({ apiPage: name => (name === 'acme-payments' ? first : Promise.resolve(anApiPage({ name, operations: operations.slice(0, 1) }))) });
    await waitFor(() => expect(result.current.chosenApi).toBe('acme-payments'));
    act(() => result.current.chooseApi('acme-loyalty'));
    await waitFor(() => expect(result.current.operations).toEqual(['refunds.create']));
    await act(async () => answerFirst(anApiPage({ operations })));
    expect(result.current.operations).toEqual(['refunds.create']);
  });

  it('hands a refusal to the shell and shows no call; an empty catalogue gives no command', async () => {
    const { result, onRefusal } = setup({ operationPage: async () => { throw new FoundryRefusal('refusé', 'Forbidden'); } });
    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'Forbidden' })));
    expect(result.current.call).toBe('unread');

    const empty = setup({ catalogue: async () => ({ ...catalogue, apis: [] }) });
    await waitFor(() => expect(empty.result.current.call).toBeNull());
  });
});

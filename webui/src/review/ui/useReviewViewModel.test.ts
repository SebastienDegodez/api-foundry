import { act, renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type Repository, type ReviewedProposal } from '../../shared/kernel/foundry';
import { aProposal, anItem, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { regeneration } from '../../shared/application/aiRegeneration';
import { WAIT, useReviewViewModel, type ReviewViewModelInput } from './useReviewViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.review.score.below': 'below {0}',
  'ui.review.autoAcceptOn': 'automatic from {0}',
  'ui.review.autoAcceptOff': 'automatic acceptance off',
  'ui.review.autoMergeOff': 'automatic merge off',
  'ui.review.autoMergeOn': 'automatic merge on',
  'ui.review.autoMerge.merged': 'merged {0} {1}',
  'ui.review.autoMerge.stopped': 'stopped: {0} {1}',
  'ui.review.autoMerge.cause.forge-refused': 'the forge refused',
  'ui.decision.accepted.by': 'Accepted by {0} · {1}',
  'ui.decision.rejected.by': 'Rejected by {0} · {1}',
  'ui.decision.reason': 'Reason: {0}',
  'ui.correct.conforms': 'conforms',
  'ui.correct.checking': 'checking',
  'ui.correct.heading': 'Correct {0}',
  'ui.reject.heading': 'Reject {0}',
  'ui.uncovered.count': '{0} uncovered',
  'ui.review.accepted': '{0} accepted',
  'ui.technique.nominal': 'Nominal',
  'ui.review.pullRequest.open': 'Open PR on {0}',
  'ui.review.pullRequest.noAccepted': 'Accept an example first',
  'ui.review.pullRequest.noRepository': 'No repository',
  'ui.refusal.TeamFolder': 'Team folder refused: {0}',
  'ui.refusal.NotYours': 'Not yours: {0}',
  'ui.origin.kind.contract': 'Contract',
  'ui.origin.kind.ai': 'AI'
};

const created = (proposalId: string, overrides: Partial<ReviewedProposal> = {}) => aProposal({ proposalId, items: [anItem()], pendingCount: 1, ...overrides });
const second = anItem({ operation: 'GET /payments', itemName: '200 ok', technique: 'boundary-values' });
const examples = [
  'apiVersion: apiexamples.microcks.io/v1alpha1',
  'operations:',
  '  POST /payments:',
  '    201 created:',
  '      request:',
  '        body:',
  '          amount: 1250',
  '      response:',
  '        status: "201"'
].join('\n');

// A promise the test settles when it wants, to make an answer arrive late or out of order.
function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<ReviewViewModelInput> = {}) {
  const onChanged = vi.fn();
  const onRefusal = vi.fn();
  const onRegenerated = vi.fn();
  const onOpened = vi.fn();
  const onUnavailable = vi.fn();
  const onPreview = vi.fn();
  const api = fakeFoundryApi({ proposal: async id => created(id), ...overrides });
  const hook = renderHook((props: Partial<ReviewViewModelInput>) => useReviewViewModel({
    api, labels, language: 'en', settings: { teamSpace: 'acme-payments', seed: 'acme-seed' }, proposalId: 'p1', regeneration: null,
    onRegenerated, onOpened, onUnavailable, onChanged, onRefusal, onPreview,
    repositories: [{ forge: 'github', name: 'acme/payments' }], repositoriesRefused: null, ...input, ...props
  }), { initialProps: {} });
  return { ...hook, api, onChanged, onRefusal, onRegenerated, onOpened, onUnavailable, onPreview };
}

const loaded = (hook: ReturnType<typeof setup>) => waitFor(() => expect(hook.result.current.loaded).toBe(true));

afterEach(() => vi.useRealTimers());

describe('useReviewViewModel', () => {
  it('cuts the operation and the scenario reference of a row where they may wrap', async () => {
    const traced = anItem({ operation: 'GET /payments/{paymentId}', scenario: { reference: 'payments.feature:Pay an unknown payment', link: '#' } });
    const hook = setup({ proposal: async id => created(id, { items: [traced] }) });
    await loaded(hook);
    const [row] = hook.result.current.rows;
    expect(row?.operationParts).toEqual(['GET ', '/payments', '/{paymentId}']);
    expect(row?.trace).toEqual({ kind: 'scenario', text: 'payments.feature:Pay an unknown payment', parts: ['payments.', 'feature:', 'Pay an unknown payment'] });
  });

  it('reads the proposal with its journal and its automatic merge, then tells how many examples wait', async () => {
    const hook = setup({
      proposal: async () => created('p1', { items: [anItem(), second], automaticAcceptance: true }),
      decisions: async () => ({ entries: [{ decision: 'accepted', operation: 'GET /payments', itemName: '200 ok', reviewer: 'Claire', decidedAt: '2026-12-02T14:05:00' }] }),
      automaticMerge: async () => ({ allowed: true, state: 'merged', address: 'https://forge/pr/42', cause: null, detail: '9f8e7d6c5b' })
    });
    expect(hook.result.current.loaded).toBe(false);
    await loaded(hook);
    const vm = hook.result.current;
    expect(vm.header).toMatchObject({
      apiName: 'Acme Payments API', apiVersion: '1.0.0', protocol: null, proposalId: 'p1', seed: 'acme-seed',
      autoAccept: { tone: 'on', text: 'automatic from 0.80' }, autoMerge: { tone: 'on', text: 'automatic merge on' }, regenerate: null
    });
    expect(vm.mergeLine).toEqual({ tone: 'merged', text: 'merged https://forge/pr/42 9f8e7d6', address: 'https://forge/pr/42' });
    expect(vm.rows.map(row => [row.number, row.itemName, row.decision])).toEqual([[1, '201 created', 'pending'], [2, '200 ok', 'pending']]);
    expect(vm.filters.map(filter => [filter.key, filter.text, filter.count, filter.pressed])).toEqual([
      ['all', 'ui.review.all', 2, true], ['nominal', 'Nominal', 1, false], ['boundary-values', 'boundary-values', 1, false]
    ]);
    expect(vm.delivery).toMatchObject({ accepted: '0 accepted', approved: false, download: 'http://foundry/api/proposals/p1/archive' });
    expect(hook.onChanged).toHaveBeenCalledWith(2);
  });

  it('says in the badge that the examples are of a gRPC service', async () => {
    const hook = setup({ proposal: async () => created('p1', { protocol: 'GRPC', items: [anItem({ operation: 'CreateRefund' })] }) });
    await waitFor(() => expect(hook.result.current.header.protocol).toEqual({ tone: 'grpc', text: 'ui.catalogue.protocol.GRPC' }));
  });

  it('says in the badge that the examples are of a GraphQL API', async () => {
    const hook = setup({ proposal: async () => created('p1', { protocol: 'GRAPHQL', items: [anItem({ operation: 'QUERY film' })] }) });
    await waitFor(() => expect(hook.result.current.header.protocol).toEqual({ tone: 'graphql', text: 'ui.catalogue.protocol.GRAPHQL' }));
  });

  it('says in the badge that the examples are of an Events API', async () => {
    const hook = setup({ proposal: async () => created('p1', { protocol: 'EVENT', items: [anItem({ operation: 'SUBSCRIBE orders/created' })] }) });
    await loaded(hook);
    expect(hook.result.current.header.protocol).toEqual({ tone: 'event', text: 'ui.catalogue.protocol.EVENT' });
  });

  it('takes the protocol from Foundry, never from an operation of REST named as one of a channel', async () => {
    const hook = setup({ proposal: async () => created('p1', { items: [anItem({ operation: 'SEND /orders' })] }) });
    await loaded(hook);
    expect(hook.result.current.header.protocol).toBeNull();
  });

  it('shows the examples of the technique chosen, numbered by their place in the proposal', async () => {
    const hook = setup({ proposal: async () => created('p1', { items: [anItem(), second] }) });
    await loaded(hook);
    act(() => hook.result.current.filters[2]?.choose());
    expect(hook.result.current.rows.map(row => [row.number, row.itemName])).toEqual([[2, '200 ok']]);
    expect(hook.result.current.filters[2]?.pressed).toBe(true);
  });

  it('tells who decided an example and when, and why it was rejected', async () => {
    const hook = setup({
      proposal: async () => created('p1', { items: [anItem({ decision: 'rejected' })] }),
      decisions: async () => ({ entries: [{ decision: 'rejected', operation: 'POST /payments', itemName: '201 created', reviewer: 'Karim', decidedAt: new Date(2026, 11, 2, 9, 7).toISOString(), reason: 'amounts are not realistic' }] })
    });
    await loaded(hook);
    expect(hook.result.current.rows[0]?.decided).toEqual({ text: 'Rejected by Karim · 09:07', cancellable: false, reason: 'Reason: amounts are not realistic' });
  });

  it('selects the example a review link names', async () => {
    const hook = setup({ proposal: async () => created('p1', { items: [anItem(), second] }) }, { focusItem: 'GET /payments 200 ok' });
    await loaded(hook);
    await waitFor(() => expect(hook.result.current.rows.map(row => row.selected)).toEqual([false, true]));
    expect(hook.result.current.preview.heading).toBe('ui.review.preview');
  });

  it('selects the linked example once: a later decision keeps the selection the person made', async () => {
    const acceptItem = vi.fn(async () => created('p1', { items: [anItem({ decision: 'accepted' }), second] }));
    const hook = setup({ proposal: async () => created('p1', { items: [anItem(), second] }), acceptItem }, { focusItem: 'GET /payments 200 ok' });
    await loaded(hook);
    await waitFor(() => expect(hook.result.current.rows.map(row => row.selected)).toEqual([false, true]));
    act(() => hook.result.current.rows[0]?.select());
    act(() => hook.result.current.rows[0]?.accept());
    await waitFor(() => expect(hook.result.current.rows[0]?.decision).toBe('accepted'));
    expect(hook.result.current.rows.map(row => row.selected)).toEqual([true, false]);
  });

  it('shows the proposal with an empty journal and a refusal when the journal cannot be read', async () => {
    const hook = setup({ decisions: async () => { throw new FoundryRefusal('Pas à vous', 'NotYours', ['Order API']); } });
    await loaded(hook);
    expect(hook.result.current.rows).toHaveLength(1);
    expect(hook.onRefusal).toHaveBeenLastCalledWith(expect.objectContaining({ reason: 'NotYours' }));
    expect(hook.onUnavailable).not.toHaveBeenCalled();
  });

  it('reports a proposal that cannot be read at first, but not a later failure of the same screen', async () => {
    const down = setup({ proposal: async () => { throw new FoundryRefusal('Unknown', 'NotFound', []); } });
    await waitFor(() => expect(down.onUnavailable).toHaveBeenCalledOnce());
    let fail = false;
    const hook = setup({ proposal: async () => { if (fail) throw new Error('down'); return created('p1'); } });
    await loaded(hook);
    fail = true;
    act(() => hook.rerender({ language: 'fr' }));
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledTimes(2));
    expect(hook.onUnavailable).not.toHaveBeenCalled();
  });

  describe('a decision', () => {
    it('accepts an example, and shows the proposal Foundry answers with', async () => {
      const acceptItem = vi.fn(async () => created('p1', { items: [anItem({ decision: 'accepted' })] }));
      const hook = setup({ acceptItem });
      await loaded(hook);
      act(() => hook.result.current.rows[0]?.accept());
      await waitFor(() => expect(hook.result.current.rows[0]?.decision).toBe('accepted'));
      expect(acceptItem).toHaveBeenCalledExactlyOnceWith('p1', expect.objectContaining({ operation: 'POST /payments', itemName: '201 created' }));
    });

    it('writes the refusal in the language of the labels, and shows nothing of it once the next answer comes', async () => {
      const acceptItem = vi.fn()
        .mockRejectedValueOnce(new FoundryRefusal('Pas à vous', 'NotYours', ['Order API']))
        .mockResolvedValueOnce(created('p1'));
      const hook = setup({ acceptItem });
      await loaded(hook);
      act(() => hook.result.current.rows[0]?.accept());
      await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Pas à vous', reason: 'NotYours', parameters: ['Order API'] }));
      act(() => hook.result.current.rows[0]?.accept());
      await waitFor(() => expect(hook.onRefusal).toHaveBeenLastCalledWith(null));
    });

    it('drops the answer of an earlier decision that arrives after a later one', async () => {
      const first = deferred<ReviewedProposal>();
      const next = deferred<ReviewedProposal>();
      const acceptItem = vi.fn().mockReturnValueOnce(first.promise).mockReturnValueOnce(next.promise);
      const hook = setup({ proposal: async () => created('p1', { items: [anItem(), second] }), acceptItem });
      await loaded(hook);
      act(() => hook.result.current.rows[0]?.accept());
      act(() => hook.result.current.rows[1]?.accept());
      await act(async () => next.resolve(created('p1', { items: [anItem({ decision: 'accepted' }), anItem({ ...second, decision: 'accepted' })] })));
      await waitFor(() => expect(hook.result.current.rows.map(row => row.decision)).toEqual(['accepted', 'accepted']));
      await act(async () => first.resolve(created('p1', { items: [anItem({ decision: 'accepted' }), second] })));
      expect(hook.result.current.rows.map(row => row.decision)).toEqual(['accepted', 'accepted']);
    });

    it('drops the answer of a proposal that was left for another one', async () => {
      const slow = deferred<ReviewedProposal>();
      const proposal = vi.fn((id: string) => (id === 'p1' ? slow.promise : Promise.resolve(created(id))));
      const hook = setup({ proposal });
      act(() => hook.rerender({ proposalId: 'p2' }));
      await waitFor(() => expect(hook.result.current.header.proposalId).toBe('p2'));
      await act(async () => slow.resolve(created('p1')));
      expect(hook.result.current.header.proposalId).toBe('p2');
    });

    it('drops the answer of an acceptance when the proposal changed meanwhile, and never reports it', async () => {
      const slow = deferred<ReviewedProposal>();
      const hook = setup({ acceptItem: () => slow.promise });
      await loaded(hook);
      act(() => hook.result.current.rows[0]?.accept());
      act(() => hook.rerender({ proposalId: 'p2' }));
      await waitFor(() => expect(hook.result.current.header.proposalId).toBe('p2'));
      hook.onRefusal.mockClear();
      await act(async () => slow.reject(new FoundryRefusal('late', 'NotYours')));
      expect(hook.onRefusal).not.toHaveBeenCalled();
      expect(hook.result.current.header.proposalId).toBe('p2');
    });

    it('reads the proposal again, in the new language, when the language changes', async () => {
      const proposal = vi.fn(async (id: string) => created(id));
      const hook = setup({ proposal });
      await loaded(hook);
      act(() => hook.rerender({ language: 'fr' }));
      await waitFor(() => expect(proposal).toHaveBeenCalledTimes(2));
    });

    it('approves the proposal and offers its archive', async () => {
      const hook = setup({ approve: async () => created('p1', { approved: true }) });
      await loaded(hook);
      act(() => hook.result.current.delivery.approve());
      await waitFor(() => expect(hook.result.current.delivery.approved).toBe(true));
    });
  });

  describe('rejecting', () => {
    it('asks for a reason, rejects with it and closes the form', async () => {
      const rejectItem = vi.fn(async () => created('p1', { items: [anItem({ decision: 'rejected' })] }));
      const hook = setup({ rejectItem });
      await loaded(hook);
      act(() => hook.result.current.rows[0]?.startRejecting());
      expect(hook.result.current.rows[0]?.rejecter).toMatchObject({ heading: 'Reject 201 created', reason: '', disabled: true });
      act(() => hook.result.current.rows[0]?.rejecter?.setReason('  '));
      expect(hook.result.current.rows[0]?.rejecter?.disabled).toBe(true);
      act(() => hook.result.current.rows[0]?.rejecter?.setReason('amounts are not realistic'));
      expect(hook.result.current.rows[0]?.rejecter?.disabled).toBe(false);
      act(() => hook.result.current.rows[0]?.rejecter?.submit());
      await waitFor(() => expect(hook.result.current.rows[0]?.rejecter).toBeNull());
      expect(rejectItem).toHaveBeenCalledExactlyOnceWith('p1', expect.objectContaining({ itemName: '201 created' }), 'amounts are not realistic');
    });

    it('keeps the form open when Foundry refuses', async () => {
      const hook = setup({ rejectItem: async () => { throw new FoundryRefusal('Closed', 'ProposalClosed'); } });
      await loaded(hook);
      act(() => hook.result.current.rows[0]?.startRejecting());
      act(() => hook.result.current.rows[0]?.rejecter?.setReason('no'));
      act(() => hook.result.current.rows[0]?.rejecter?.submit());
      await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Closed', reason: 'ProposalClosed', parameters: [] }));
      expect(hook.result.current.rows[0]?.rejecter).not.toBeNull();
    });
  });

  describe('correcting', () => {
    const editing = async (overrides: Parameters<typeof fakeFoundryApi>[0] = {}) => {
      vi.useFakeTimers({ shouldAdvanceTime: true });
      const hook = setup({ proposal: async () => created('p1', { files: [{ path: 'x', content: examples }] }), ...overrides });
      await loaded(hook);
      act(() => hook.result.current.rows[0]?.edit());
      return hook;
    };
    const type = (hook: ReturnType<typeof setup>, text: string) => act(() => hook.result.current.rows[0]?.editor?.fields[0]?.change(text));
    const pause = () => act(async () => { await vi.advanceTimersByTimeAsync(WAIT); });

    it('opens the editor on the values of the example, blocks nothing until a value is typed', async () => {
      const hook = await editing();
      expect(hook.result.current.rows[0]?.editor).toMatchObject({
        heading: 'Correct 201 created', nothing: false, blocked: false,
        fields: [{ id: 'edit-1-0', path: 'request.body.amount', value: '1250', invalid: false, conformance: null }]
      });
      expect(hook.result.current.rows[0]?.pending).toBe(true);
    });

    it('blocks Accept while a value is checked, then shows what the contract says of it', async () => {
      const validateValue = vi.fn(async () => ({ conforms: true, findings: [] }));
      const hook = await editing({ validateValue });
      type(hook, '0.10');
      expect(hook.result.current.rows[0]?.editor).toMatchObject({ blocked: true });
      expect(hook.result.current.rows[0]?.editor?.fields[0]).toMatchObject({ value: '0.10', conformance: { id: 'verdict-1-0', tone: 'checking', text: 'checking' } });
      expect(validateValue).not.toHaveBeenCalled();
      await pause();
      await waitFor(() => expect(hook.result.current.rows[0]?.editor?.blocked).toBe(false));
      expect(validateValue).toHaveBeenCalledExactlyOnceWith('p1', expect.objectContaining({ itemName: '201 created' }), 'request.body.amount', '0.10');
      expect(hook.result.current.rows[0]?.editor?.fields[0]).toMatchObject({ invalid: false, conformance: { tone: 'conforms', text: '✓ conforms' }, describedBy: 'verdict-1-0' });
    });

    it('shows the refusal of the contract under the field and keeps Accept blocked', async () => {
      const hook = await editing({ validateValue: async () => ({ conforms: false, findings: [{ reason: 'OutOfEnum', detail: 'S, M', location: '', message: 'outside the enum S, M' }] }) });
      type(hook, 'XL');
      await pause();
      await waitFor(() => expect(hook.result.current.rows[0]?.editor?.fields[0]?.invalid).toBe(true));
      expect(hook.result.current.rows[0]?.editor?.fields[0]).toMatchObject({ refused: true, conformance: { tone: 'refused', text: 'outside the enum S, M' } });
      expect(hook.result.current.rows[0]?.editor?.blocked).toBe(true);
    });

    it('writes a refusal of Foundry itself in the language of the labels', async () => {
      const hook = await editing({ validateValue: async () => { throw new FoundryRefusal('Pas à vous', 'NotYours', ['Order API']); } });
      type(hook, '1');
      await pause();
      await waitFor(() => expect(hook.result.current.rows[0]?.editor?.fields[0]?.conformance?.text).toBe('Not yours: Order API'));
    });

    it('asks once for a burst of keystrokes, and keeps only the answer to the latest one', async () => {
      const slow = deferred<{ conforms: boolean; findings: never[] }>();
      const validateValue = vi.fn()
        .mockReturnValueOnce(slow.promise)
        .mockResolvedValueOnce({ conforms: false, findings: [{ reason: 'x', detail: '', location: '', message: 'too small' }] });
      const hook = await editing({ validateValue });
      type(hook, '1');
      type(hook, '12');
      expect(validateValue).not.toHaveBeenCalled();
      await pause();
      expect(validateValue).toHaveBeenCalledTimes(1);
      type(hook, '123');
      await pause();
      await waitFor(() => expect(hook.result.current.rows[0]?.editor?.fields[0]?.conformance?.text).toBe('too small'));
      await act(async () => slow.resolve({ conforms: true, findings: [] }));
      expect(hook.result.current.rows[0]?.editor?.fields[0]?.conformance?.text).toBe('too small');
    });

    it('drops the answer of a check when the editor was closed', async () => {
      const slow = deferred<{ conforms: boolean; findings: never[] }>();
      const hook = await editing({ validateValue: () => slow.promise });
      type(hook, '1');
      await pause();
      act(() => hook.result.current.rows[0]?.editor?.cancel());
      act(() => hook.result.current.rows[0]?.edit());
      await act(async () => slow.resolve({ conforms: true, findings: [] }));
      expect(hook.result.current.rows[0]?.editor?.fields[0]?.conformance).toBeNull();
    });

    it('follows the values typed in the preview and in the class under the technique', async () => {
      const hook = await editing();
      expect(hook.result.current.preview.example?.requestBody).toContain('"amount": 1250');
      type(hook, '0.10');
      expect(hook.result.current.preview.example?.requestBody).toContain('"amount": 0.10');
      expect(hook.result.current.rows[0]?.subtitle).toBe('amount = 1250 → 0.10');
    });

    it('corrects each changed value, one after the other, then closes the editor', async () => {
      const correctItem = vi.fn(async () => created('p1'));
      const hook = await editing({ correctItem });
      type(hook, '0.10');
      await pause();
      await waitFor(() => expect(hook.result.current.rows[0]?.editor?.blocked).toBe(false));
      act(() => hook.result.current.rows[0]?.editor?.save());
      await waitFor(() => expect(hook.result.current.rows[0]?.editor).toBeNull());
      expect(correctItem).toHaveBeenCalledExactlyOnceWith('p1', expect.objectContaining({ itemName: '201 created' }), 'request.body.amount', '0.10');
    });

    it('accepts the example as corrected: the corrections first, then the acceptance', async () => {
      const calls: string[] = [];
      const hook = await editing({
        correctItem: async () => { calls.push('correct'); return created('p1'); },
        acceptItem: async () => { calls.push('accept'); return created('p1', { items: [anItem({ decision: 'accepted' })] }); }
      });
      type(hook, '0.10');
      await pause();
      await waitFor(() => expect(hook.result.current.rows[0]?.editor?.blocked).toBe(false));
      act(() => hook.result.current.rows[0]?.editor?.acceptCorrected());
      await waitFor(() => expect(hook.result.current.rows[0]?.decision).toBe('accepted'));
      expect(calls).toEqual(['correct', 'accept']);
    });

    it('stops at the first correction Foundry refuses, without accepting', async () => {
      const acceptItem = vi.fn(async () => created('p1'));
      const hook = await editing({ correctItem: async () => { throw new FoundryRefusal('Outside the contract', 'OutOfContract'); }, acceptItem });
      type(hook, '0.10');
      await pause();
      await waitFor(() => expect(hook.result.current.rows[0]?.editor?.blocked).toBe(false));
      act(() => hook.result.current.rows[0]?.editor?.acceptCorrected());
      await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Outside the contract', reason: 'OutOfContract', parameters: [] }));
      expect(acceptItem).not.toHaveBeenCalled();
      expect(hook.result.current.rows[0]?.editor).not.toBeNull();
    });

    it('closes the editor with Cancel, and the form of rejection opens in its place', async () => {
      const hook = await editing();
      act(() => hook.result.current.rows[0]?.startRejecting());
      expect(hook.result.current.rows[0]?.editor).toBeNull();
      expect(hook.result.current.rows[0]?.rejecter).not.toBeNull();
    });
  });

  describe('« Regenerate AI »', () => {
    const withAi = (decision = 'pending') => created('p1', { items: [anItem({ decision, values: [{ path: 'request.body.amount', value: '1', origin: 'ai x y', originText: 'AI', kind: 'ai' }] })] });

    it('is offered for the proposal a generation created, holding a value of the AI and nothing decided', async () => {
      const again = regeneration('p1', async () => ({ proposalId: 'p2', items: [] }));
      const hook = setup({ proposal: async () => withAi() }, { regeneration: again });
      await loaded(hook);
      expect(hook.result.current.header.regenerate).toEqual({ disabled: false, run: expect.any(Function) });
      expect(hook.result.current.rows[0]?.ai).toBe(true);
    });

    it('is not offered once an example is decided, for another proposal, or without a known generation', async () => {
      const again = regeneration('p1', async () => ({ proposalId: 'p2', items: [] }));
      const decided = setup({ proposal: async () => withAi('accepted') }, { regeneration: again });
      await loaded(decided);
      expect(decided.result.current.header.regenerate).toBeNull();
      const other = setup({ proposal: async () => withAi() }, { regeneration: regeneration('p9', async () => ({ proposalId: 'p2', items: [] })) });
      await loaded(other);
      expect(other.result.current.header.regenerate).toBeNull();
      const unknown = setup({ proposal: async () => withAi() });
      await loaded(unknown);
      expect(unknown.result.current.header.regenerate).toBeNull();
    });

    it('sends the generation again, waits for the answer, then hands the new proposal to the screen', async () => {
      const answer = deferred<{ proposalId: string; items: [] }>();
      const send = vi.fn(() => answer.promise);
      const hook = setup({ proposal: async () => withAi() }, { regeneration: regeneration('p1', send) });
      await loaded(hook);
      act(() => hook.result.current.header.regenerate?.run());
      expect(hook.result.current.header.regenerate?.disabled).toBe(true);
      act(() => hook.result.current.header.regenerate?.run());
      expect(send).toHaveBeenCalledExactlyOnceWith(true);
      await act(async () => answer.resolve({ proposalId: 'p2', items: [] }));
      await waitFor(() => expect(hook.onRegenerated).toHaveBeenCalledExactlyOnceWith(expect.objectContaining({ proposalId: 'p2' })));
      expect(hook.result.current.header.regenerate?.disabled).toBe(false);
    });

    it('says why it failed and stays offered', async () => {
      const again = regeneration('p1', async () => { throw new FoundryRefusal('AI is off', 'AiOff'); });
      const hook = setup({ proposal: async () => withAi() }, { regeneration: again });
      await loaded(hook);
      act(() => hook.result.current.header.regenerate?.run());
      await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'AI is off', reason: 'AiOff', parameters: [] }));
      expect(hook.result.current.header.regenerate?.disabled).toBe(false);
    });

    it('drops the answer when the screen moved to another proposal meanwhile', async () => {
      const answer = deferred<{ proposalId: string; items: [] }>();
      const hook = setup({ proposal: async id => (id === 'p1' ? withAi() : created(id)) }, { regeneration: regeneration('p1', () => answer.promise) });
      await loaded(hook);
      act(() => hook.result.current.header.regenerate?.run());
      act(() => hook.rerender({ proposalId: 'p3' }));
      await waitFor(() => expect(hook.result.current.header.proposalId).toBe('p3'));
      await act(async () => answer.resolve({ proposalId: 'p2', items: [] }));
      expect(hook.onRegenerated).not.toHaveBeenCalled();
    });
  });

  describe('an automatic acceptance', () => {
    const accepted = created('p1', { items: [anItem({ decision: 'automatically_accepted' })], automaticAcceptance: true });

    it('can be cancelled once, and the withdrawal proposal it names opens on request', async () => {
      const proposal = vi.fn(async (id: string) => (id === 'w1' ? created('w1') : accepted));
      const cancelAcceptance = vi.fn(async () => ({ proposal: accepted, withdrawalProposalId: 'w1' }));
      const hook = setup({ proposal, cancelAcceptance });
      await loaded(hook);
      expect(hook.result.current.rows[0]?.decided?.cancellable).toBe(true);
      act(() => hook.result.current.rows[0]?.cancelAcceptance());
      await waitFor(() => expect(hook.result.current.withdrawal).not.toBeNull());
      expect(cancelAcceptance).toHaveBeenCalledExactlyOnceWith('p1', expect.objectContaining({ itemName: '201 created' }));
      act(() => hook.result.current.withdrawal?.open());
      expect(hook.onOpened).toHaveBeenCalledExactlyOnceWith('w1');
      expect(hook.result.current.withdrawal).toBeNull();
    });

    it('targets the withdrawal proposal in every action once the screen follows it', async () => {
      const acceptItem = vi.fn(async (id: string) => created(id));
      const cancelAcceptance = vi.fn(async () => ({ proposal: accepted, withdrawalProposalId: 'w1' }));
      const hook = setup({ proposal: async (id: string) => (id === 'w1' ? created('w1') : accepted), acceptItem, cancelAcceptance },
        { onOpened: (id: string) => hook.rerender({ proposalId: id }) });
      await loaded(hook);
      act(() => hook.result.current.rows[0]?.cancelAcceptance());
      await waitFor(() => expect(hook.result.current.withdrawal).not.toBeNull());
      act(() => hook.result.current.withdrawal?.open());
      await waitFor(() => expect(hook.result.current.header.proposalId).toBe('w1'));
      await loaded(hook);
      act(() => hook.result.current.rows[0]?.accept());
      await waitFor(() => expect(acceptItem).toHaveBeenCalledExactlyOnceWith('w1', expect.anything()));
    });

    it('does not offer the withdrawal when the proposal was not approved yet', async () => {
      const hook = setup({ proposal: async () => accepted, cancelAcceptance: async () => ({ proposal: accepted, withdrawalProposalId: null }) });
      await loaded(hook);
      act(() => hook.result.current.rows[0]?.cancelAcceptance());
      await waitFor(() => expect(hook.onChanged).toHaveBeenCalledTimes(2));
      expect(hook.result.current.withdrawal).toBeNull();
    });
  });

  it('says where the merge stopped, with the cause in the language of the labels', async () => {
    const hook = setup({ automaticMerge: async () => ({ allowed: true, state: 'stopped', address: null, cause: 'forge-refused', detail: 'Review required' }) });
    await loaded(hook);
    expect(hook.result.current.mergeLine).toEqual({ tone: 'stopped', text: 'stopped: the forge refused Review required', address: null });
  });

  it('shows the proposal even when its automatic merge cannot be read', async () => {
    const hook = setup({ automaticMerge: async () => { throw new FoundryRefusal('No', 'x'); } });
    await loaded(hook);
    expect(hook.result.current.mergeLine).toBeNull();
    expect(hook.result.current.header.autoMerge.tone).toBe('off');
  });

  it('explains the confidence of the example selected and the sources of its values', async () => {
    const hook = setup({ proposal: async () => created('p1', { items: [anItem({ values: [{ path: 'request.body.amount', value: '1250', origin: 'contract', originText: 'from the contract', kind: 'contract' }], notes: [{ path: 'response.body.amount', reason: 'OutsideContract' }] })] }) });
    await loaded(hook);
    const why = hook.result.current.why;
    expect(why?.reasons.map(reason => [reason.code, reason.text])).toEqual([
      ['schema.example v1', 'Nominal'], [null, 'ui.review.valueFrom'], [null, 'amount: ui.note.OutsideContract']
    ]);
    expect(why?.confidence).toMatchObject({ below: false, none: false, heading: 'ui.review.score.heading', belowHeading: null, shares: [{ kind: 'contract', origin: 'Contract', contribution: '0.90' }] });
    expect(why?.allValues.values).toEqual([{ path: 'request.body.amount', text: 'request.body.amount = 1250 (from the contract)' }]);
    expect(hook.result.current.rows[0]?.outside).toBe('ui.review.outsideContract');
  });

  it('says in one line the fields the query of an example did not ask for', async () => {
    const notes = ['amount', 'policy.holder'].map(field => ({ path: `response.body.data.claim.${field}`, reason: 'FieldsNotAsked' }));
    const hook = setup({ proposal: async () => created('p1', { items: [anItem({ values: [], notes })] }) });
    await loaded(hook);
    expect(hook.result.current.why?.reasons.map(reason => reason.text)).toEqual(['Nominal', 'amount, policy.holder: ui.note.FieldsNotAsked']);
  });

  describe('the opening of the pull request (zone 6)', () => {
    const accepted = created('p1', { items: [anItem({ decision: 'accepted' })], pendingCount: 0 });
    const repositories: Repository[] = [{ forge: 'azure-devops', name: 'contoso/Payments/order-api' }];

    it('opens the Preview from « Open preview », whatever was decided', async () => {
      const hook = setup();
      await loaded(hook);
      act(() => hook.result.current.delivery.openPreview());
      expect(hook.onPreview).toHaveBeenCalledTimes(1);
    });

    it('opens the Preview from « Open PR », named after the forge of the first repository, once an example is accepted', async () => {
      const hook = setup({ proposal: async () => accepted }, { repositories });
      await loaded(hook);
      const { pullRequest, unavailable } = hook.result.current.delivery;
      expect(pullRequest).toMatchObject({ text: 'Open PR on Azure DevOps', disabled: false, describedBy: undefined });
      expect(unavailable).toBeNull();
      act(() => pullRequest.open());
      expect(hook.onPreview).toHaveBeenCalledTimes(1);
    });

    it('keeps « Open PR » closed, and says why under the bar, while no example is accepted', async () => {
      const hook = setup();
      await loaded(hook);
      expect(hook.result.current.delivery.pullRequest).toMatchObject({ text: 'Open PR on GitHub', disabled: true, describedBy: 'pull-request-unavailable' });
      expect(hook.result.current.delivery.unavailable).toEqual({ alert: false, text: 'Accept an example first' });
    });

    it('keeps « Open PR » closed when the team space reaches no repository, or before it is known', async () => {
      const none = setup({ proposal: async () => accepted }, { repositories: [] });
      await loaded(none);
      expect(none.result.current.delivery.pullRequest.disabled).toBe(true);
      expect(none.result.current.delivery.unavailable?.text).toBe('No repository');
      const unknown = setup({ proposal: async () => accepted }, { repositories: null });
      await loaded(unknown);
      expect(unknown.result.current.delivery.pullRequest.disabled).toBe(true);
      expect(unknown.result.current.delivery.unavailable).toBeNull();
    });

    it('writes the refusal of the team folder in the language of the labels, as an alert', async () => {
      const hook = setup({ proposal: async () => accepted }, {
        repositories: [], repositoriesRefused: { message: 'Refused', reason: 'TeamFolder', parameters: ['git'] }
      });
      await loaded(hook);
      expect(hook.result.current.delivery.pullRequest.disabled).toBe(true);
      expect(hook.result.current.delivery.unavailable).toEqual({ alert: true, text: 'Team folder refused: git' });
    });
  });
});

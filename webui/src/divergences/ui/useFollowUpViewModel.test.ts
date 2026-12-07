import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type DivergenceFollowUps, type FollowUp } from '../../shared/application/FoundryApi';
import { operations } from '../application/divergences';
import { aCorrection, aDivergenceFollowUps, aDivergenceList, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useFollowUpViewModel, type FollowUpViewModelInput } from './useFollowUpViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.followUp.createPr': 'Create the pull request',
  'ui.followUp.proposeTest': 'Propose the test',
  'ui.followUp.ignoreRule': 'Ignore this rule',
  'ui.followUp.state.alert': 'Alert · {0}',
  'ui.followUp.pr.on-demand': 'PR on demand',
  'ui.followUp.decided': '{0} · {1} · {2}',
  'ui.followUp.choice.implementation-suspect': 'Implementation looks wrong',
  'ui.followUp.test.heading': 'Test of {0}',
  'ui.followUp.test.service': 'Service {0}',
  'ui.followUp.test.link': 'Open the test of {0}',
  'ui.refusal.DivergenceNotFound': 'No such divergence'
};

const [post, get] = operations(aDivergenceList());
const refusal = new FoundryRefusal('Divergence unknown', 'DivergenceNotFound');

// A promise the test settles when it wants, to make an answer arrive late.
function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<FollowUpViewModelInput> = {}) {
  const calls = { onAnswered: vi.fn(), onPreview: vi.fn(), onBusy: vi.fn(), onRefusal: vi.fn() };
  const api = fakeFoundryApi(overrides);
  const hook = renderHook((props: Partial<FollowUpViewModelInput>) => useFollowUpViewModel({
    api, labels, operation: post!, followUps: aDivergenceFollowUps(), ...calls, ...input, ...props
  }), { initialProps: {} });
  return { ...hook, api, ...calls };
}

describe('useFollowUpViewModel', () => {
  it('lists the divergences of the operation, the state of the one chosen, and the contract outdated as the first choice', () => {
    const { result } = setup();
    const vm = result.current;
    expect(vm.divergence.options.map(option => option.text)).toEqual(['request · customer.email', '201 · header x-request-id']);
    expect(vm.divergence.state).toBe('Alert · PR on demand');
    expect(vm.choices.map(choice => [choice.value, choice.checked])).toEqual([['contract-outdated', true], ['implementation-suspect', false]]);
    expect(vm.follow.text).toBe('Create the pull request');
    expect(vm.decided).toBeNull();
    expect(vm.proposal).toBeNull();
  });

  it('shows no state before the follow-ups are read, and who decided once one was', () => {
    const none = setup({}, { followUps: null });
    expect(none.result.current.divergence.state).toBeNull();
    const decided: FollowUp = { ...aDivergenceFollowUps().followUps[0]!, choice: 'implementation-suspect', decider: 'ines', decidedAt: '2026-04-02T10:02:00Z' };
    const followUps: DivergenceFollowUps = aDivergenceFollowUps({ followUps: [decided] });
    expect(setup({}, { followUps }).result.current.decided).toBe('Implementation looks wrong · ines · 2026-04-02 10:02');
  });

  it('journals « the contract is outdated » for the divergence chosen, then previews the update of the contract', async () => {
    const decideDivergence = vi.fn(fakeFoundryApi().decideDivergence);
    const preview = aCorrection({ apiName: 'Payments API', apiVersion: '1.0.0', digest: 'ab12' });
    const divergenceContractUpdate = vi.fn(async () => preview);
    const hook = setup({ decideDivergence, divergenceContractUpdate });
    act(() => hook.result.current.divergence.choose(1));
    act(() => hook.result.current.follow.run());
    await waitFor(() => expect(hook.onPreview).toHaveBeenCalledWith(preview));
    expect(decideDivergence).toHaveBeenCalledWith({
      apiName: 'Payments API', apiVersion: '1.0.0', operation: 'POST /payments', part: '201', location: 'header', field: 'x-request-id', rule: 'header-not-declared'
    }, 'contract-outdated');
    expect(divergenceContractUpdate).toHaveBeenCalledWith('Payments API', '1.0.0');
    expect(hook.onAnswered).toHaveBeenCalledOnce();
    expect(hook.onRefusal).not.toHaveBeenCalled();
    expect(hook.onBusy.mock.calls).toEqual([[true], [false]]);
  });

  it('journals « the implementation looks wrong », then proposes the Microcks test, a link to a web address only', async () => {
    const divergenceTestProposal = vi.fn(async (apiName: string, apiVersion: string, operation: string) => ({
      apiName, apiVersion, operation, service: 'Payments API:1.0.0', address: 'https://microcks.acme.test/#/tests/new', contractChanged: false
    }));
    const hook = setup({ divergenceTestProposal });
    act(() => hook.result.current.choices[1]!.choose());
    expect(hook.result.current.follow.text).toBe('Propose the test');
    act(() => hook.result.current.follow.run());
    await waitFor(() => expect(hook.result.current.proposal).not.toBeNull());
    expect(divergenceTestProposal).toHaveBeenCalledWith('Payments API', '1.0.0', 'POST /payments');
    expect(hook.result.current.proposal).toEqual({
      heading: 'Test of POST /payments', service: 'Service Payments API:1.0.0',
      link: { href: 'https://microcks.acme.test/#/tests/new', text: 'Open the test of POST /payments' }, unchanged: 'ui.followUp.test.unchanged'
    });
    expect(hook.onPreview).not.toHaveBeenCalled();
    // The divergence changes: the proposal was made for the other one.
    act(() => hook.result.current.divergence.choose(1));
    expect(hook.result.current.proposal).toBeNull();
  });

  it('shows no link for an address that is not a web address', async () => {
    const hook = setup({
      divergenceTestProposal: async (apiName, apiVersion, operation) => ({ apiName, apiVersion, operation, service: 's', address: 'javascript:alert(1)', contractChanged: false })
    });
    act(() => hook.result.current.choices[1]!.choose());
    act(() => hook.result.current.follow.run());
    await waitFor(() => expect(hook.result.current.proposal).not.toBeNull());
    expect(hook.result.current.proposal?.link.href).toBeNull();
  });

  it('ignores the rule for this API without previewing or proposing anything', async () => {
    const decideDivergence = vi.fn(fakeFoundryApi().decideDivergence);
    const divergenceContractUpdate = vi.fn(fakeFoundryApi().divergenceContractUpdate);
    const hook = setup({ decideDivergence, divergenceContractUpdate });
    act(() => hook.result.current.ignore.run());
    await waitFor(() => expect(hook.onAnswered).toHaveBeenCalledOnce());
    expect(decideDivergence).toHaveBeenCalledWith(expect.objectContaining({ rule: 'required-field-absent' }), 'rule-ignored');
    await waitFor(() => expect(hook.onBusy).toHaveBeenLastCalledWith(false));
    expect(divergenceContractUpdate).not.toHaveBeenCalled();
    expect(hook.onPreview).not.toHaveBeenCalled();
  });

  it('disables the divergence, the choice and the buttons while a decision is sent, sends it once, and shows its answer', async () => {
    const sent = deferred<FollowUp>();
    const decideDivergence = vi.fn(() => sent.promise);
    const hook = setup({ decideDivergence });
    act(() => hook.result.current.follow.run());
    await waitFor(() => expect(hook.result.current.follow.disabled).toBe(true));
    const vm = hook.result.current;
    expect([vm.divergence.busy, vm.ignore.disabled, ...vm.choices.map(choice => choice.disabled)]).toEqual([true, true, true, true]);
    // Nothing the person does meanwhile changes what is sent, or sends it again.
    act(() => vm.divergence.choose(1));
    act(() => vm.follow.run());
    act(() => vm.ignore.run());
    expect(decideDivergence).toHaveBeenCalledOnce();
    expect(hook.result.current.divergence.value).toBe(0);
    await act(async () => sent.resolve({ ...aDivergenceFollowUps().followUps[0]!, choice: 'contract-outdated' }));
    await waitFor(() => expect(hook.result.current.follow.disabled).toBe(false));
    expect(hook.onAnswered).toHaveBeenCalledOnce();
    expect(hook.onPreview).toHaveBeenCalledOnce();
  });

  it('says why a decision was refused and previews nothing', async () => {
    const hook = setup({ decideDivergence: async () => { throw refusal; } });
    act(() => hook.result.current.follow.run());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Divergence unknown', reason: 'DivergenceNotFound', parameters: [] }));
    expect(hook.onAnswered).not.toHaveBeenCalled();
    expect(hook.onPreview).not.toHaveBeenCalled();
    expect(hook.result.current.follow.disabled).toBe(false);
    expect(hook.onBusy.mock.calls).toEqual([[true], [false]]);
  });

  it('keeps the decision journaled when the update of the contract is refused, and says why', async () => {
    const hook = setup({ divergenceContractUpdate: async () => { throw refusal; } });
    act(() => hook.result.current.follow.run());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalled());
    expect(hook.onAnswered).toHaveBeenCalledOnce();
    expect(hook.onPreview).not.toHaveBeenCalled();
    expect(hook.result.current.follow.disabled).toBe(false);
  });

  it('targets the operation and the divergence the screen shows at the click, not the first ones', async () => {
    const decideDivergence = vi.fn(fakeFoundryApi().decideDivergence);
    const divergenceContractUpdate = vi.fn(fakeFoundryApi().divergenceContractUpdate);
    const hook = setup({ decideDivergence, divergenceContractUpdate });
    hook.rerender({ operation: get! });
    act(() => hook.result.current.follow.run());
    await waitFor(() => expect(hook.onPreview).toHaveBeenCalled());
    expect(decideDivergence).toHaveBeenCalledWith(expect.objectContaining({ operation: 'GET /payments/{id}', part: '202', location: 'status' }), 'contract-outdated');
  });

  it('drops the answers of a screen that ended and lets its screen above know nothing is left running', async () => {
    const sent = deferred<FollowUp>();
    const hook = setup({ decideDivergence: () => sent.promise });
    act(() => hook.result.current.follow.run());
    await waitFor(() => expect(hook.result.current.follow.disabled).toBe(true));
    hook.unmount();
    expect(hook.onBusy).toHaveBeenLastCalledWith(false);
    await act(async () => sent.resolve(aDivergenceFollowUps().followUps[0]!));
    expect(hook.onAnswered).not.toHaveBeenCalled();
    expect(hook.onPreview).not.toHaveBeenCalled();
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });
});

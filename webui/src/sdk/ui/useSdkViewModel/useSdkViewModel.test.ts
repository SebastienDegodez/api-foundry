import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal } from '../../../shared/kernel/foundry';
import { anApiPage, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useSdkViewModel, type SdkViewModelInput } from './useSdkViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.sdk.ready': 'prêt',
  'ui.sdk.origin.contractValue': 'v{0}, en vigueur',
  'ui.sdk.snippet.mock': 'Vise par défaut le mock de l\'API : {0}',
};

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const copyText = vi.fn(async () => {});
  const api = fakeFoundryApi(overrides);
  const hook = renderHook((props: Partial<SdkViewModelInput>) =>
    useSdkViewModel({ api, name: 'acme-payments', labels, onRefusal, copyText, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal, copyText };
}

describe('useSdkViewModel', () => {
  it('shows no card until Foundry names its generator', () => {
    const hook = setup({ clientGenerator: () => new Promise(() => {}) });
    expect(hook.result.current.lines).toBeNull();
    hook.unmount();
  });

  it('gives the .NET card ready, the command of the API and where its client comes from (AC-05)', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.origin[0]?.value).toBe('v2.3.0, en vigueur'));
    expect(hook.result.current.lines?.cards.map(card => card.state)).toEqual(['prêt']);
    expect(hook.result.current.lines?.command).toBe('foundry client generate acme-payments --lang csharp');
    expect(hook.result.current.lines?.snippet).toContain('https://microcks.acme.internal/rest/acme-payments/2.3.0');
    hook.unmount();
  });

  it('adds the facts of the API the catalogue keeps, and the count of its verified examples (EP-004-S03 AC-03, AC-04)', async () => {
    const hook = setup({
      catalogue: async () => ({
        apis: [{ name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] },
          examples: { reviewed: 9, deliveredAt: null, verified: 7, verifiedAt: null } }],
        verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'], recentChanges: [],
      }),
    });
    await waitFor(() => expect(hook.result.current.verified).toEqual({ text: 'ui.sdk.verified.many', unverified: null }));
    expect(hook.result.current.origin.map(row => row.name)).toContain('ui.sdk.origin.audit');
    hook.unmount();
  });

  it('shows no count of verified examples while the catalogue does not hold the API', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.lines).not.toBeNull());
    expect(hook.result.current.verified).toBeNull();
    hook.unmount();
  });

  it('copies the command as it is, then says so', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.lines).not.toBeNull());
    expect(hook.result.current.copied).toBe(false);
    await act(async () => hook.result.current.copy());
    expect(hook.copyText).toHaveBeenCalledWith('foundry client generate acme-payments --lang csharp');
    expect(hook.result.current.copied).toBe(true);
    hook.unmount();
  });

  it('copies nothing before the generator is read, and tells a clipboard that refuses', async () => {
    const waiting = setup({ clientGenerator: () => new Promise(() => {}) });
    act(() => waiting.result.current.copy());
    expect(waiting.copyText).not.toHaveBeenCalled();
    waiting.unmount();
    const refused = setup();
    refused.copyText.mockRejectedValueOnce(new FoundryRefusal('presse-papiers refusé'));
    await waitFor(() => expect(refused.result.current.lines).not.toBeNull());
    await act(async () => refused.result.current.copy());
    expect(refused.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'presse-papiers refusé' }));
    expect(refused.result.current.copied).toBe(false);
    refused.unmount();
  });

  it('tells a refusal of the generator to the shell, and leaves the contract out when the page of the API fails', async () => {
    const hook = setup({
      clientGenerator: async () => { throw new FoundryRefusal('injoignable'); },
      apiPage: async () => { throw new FoundryRefusal('page'); },
    });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'injoignable' })));
    expect(hook.onRefusal).toHaveBeenCalledTimes(1);
    expect([hook.result.current.lines, hook.result.current.origin.map(row => row.name)]).toEqual([null, ['ui.sdk.origin.generated', 'ui.sdk.origin.version']]);
    hook.unmount();
  });

  it('drops the answer of an API no longer open', async () => {
    const answers: ((page: ReturnType<typeof anApiPage>) => void)[] = [];
    const hook = setup({ apiPage: () => new Promise(resolve => { answers.push(resolve); }) });
    await waitFor(() => expect(answers).toHaveLength(1));
    hook.rerender({ name: 'acme-ledger' });
    await waitFor(() => expect(answers).toHaveLength(2));
    await act(async () => answers[0]!(anApiPage({ version: '9.9.9' })));
    expect(hook.result.current.origin.map(row => row.value)).not.toContain('v9.9.9, en vigueur');
    await waitFor(() => expect(hook.result.current.lines?.command).toBe('foundry client generate acme-ledger --lang csharp'));
    hook.unmount();
  });
});

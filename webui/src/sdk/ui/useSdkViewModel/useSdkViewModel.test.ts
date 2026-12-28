import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal } from '../../../shared/kernel/foundry';
import { anApiPage, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useSdkViewModel, type SdkViewModelInput } from './useSdkViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.sdk.proved': 'Éprouvé par Foundry',
  'ui.sdk.notProved': 'Pas encore éprouvé par Foundry',
  'ui.sdk.origin.contractValue': 'v{0}, en vigueur',
  'ui.sdk.snippet.mock': 'Vise par défaut le mock de l\'API : {0}',
  'ui.sdk.language.csharp': '.NET',
  'ui.sdk.state.toInitialize': 'à initialiser',
  'ui.sdk.repository.line': '{0} · {1}',
  'ui.sdk.state.initializing': 'initialisation en cours',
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

  it('gives the card of .NET, the command of the API and where its client comes from (AC-05)', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.origin[0]?.value).toBe('v2.3.0, en vigueur'));
    expect(hook.result.current.lines?.cards.map(card => card.mentions.proof)).toEqual(['Éprouvé par Foundry', 'Éprouvé par Foundry', 'Pas encore éprouvé par Foundry']);
    expect(hook.result.current.lines?.call?.command).toBe('foundry client generate acme-payments --lang csharp');
    expect(hook.result.current.lines?.call?.snippet).toContain('https://microcks.acme.internal/rest/acme-payments/2.3.0');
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
    await act(async () => hook.result.current.copy('foundry client generate acme-payments --lang csharp'));
    expect(hook.copyText).toHaveBeenCalledWith('foundry client generate acme-payments --lang csharp');
    expect(hook.result.current.copied).toBe(true);
    hook.unmount();
  });

  it('gives the command of the operations used, an operation of the API as example, once its page is read (EP-004-S04 AC-05)', async () => {
    const hook = setup({ apiPage: async name => anApiPage({ name, operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: null }] }) });
    await waitFor(() => expect(hook.result.current.lines?.call?.operations?.command).toBe('foundry client generate acme-payments --ops refunds.create --lang csharp'));
    await act(async () => hook.result.current.copy(hook.result.current.lines!.call!.operations!.command));
    expect(hook.copyText).toHaveBeenCalledWith('foundry client generate acme-payments --ops refunds.create --lang csharp');
    hook.unmount();
  });

  it('shows the commands of the language the person chooses, and starts again from .NET with another API (EP-004-S20 AC-02)', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.lines).not.toBeNull());
    await act(async () => hook.result.current.copy('foundry client generate acme-payments --lang csharp'));

    act(() => hook.result.current.choose('python'));

    expect([hook.result.current.lines?.chosen, hook.result.current.lines?.call?.command, hook.result.current.copied])
      .toEqual(['python', 'foundry client generate acme-payments --lang python', false]);
    expect(hook.result.current.checked).toContain('ui.sdk.checked.python');
    act(() => hook.result.current.choose('typescript'));
    expect(hook.result.current.checked).toContain('ui.sdk.checked.notProved');
    hook.rerender({ name: 'acme-ledger' });
    await waitFor(() => expect(hook.result.current.lines?.call?.command).toBe('foundry client generate acme-ledger --lang csharp'));
    hook.unmount();
  });

  it('copies nothing before the generator is read, and tells a clipboard that refuses', async () => {
    const waiting = setup({ clientGenerator: () => new Promise(() => {}) });
    act(() => waiting.result.current.copy('foundry client generate acme-payments --lang csharp'));
    expect(waiting.copyText).not.toHaveBeenCalled();
    waiting.unmount();
    const refused = setup();
    refused.copyText.mockRejectedValueOnce(new FoundryRefusal('presse-papiers refusé'));
    await waitFor(() => expect(refused.result.current.lines).not.toBeNull());
    await act(async () => refused.result.current.copy('foundry client generate acme-payments --lang csharp'));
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
    expect([hook.result.current.lines, hook.result.current.origin.map(row => row.name)]).toEqual([null, ['ui.sdk.origin.operations', 'ui.sdk.origin.generated', 'ui.sdk.origin.version']]);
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
    await waitFor(() => expect(hook.result.current.lines?.call?.command).toBe('foundry client generate acme-ledger --lang csharp'));
    hook.unmount();
  });

  it('shows the SDK repository given for the API, to initialise, and none when it cannot be read (EP-007 AC-01)', async () => {
    const given = { api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'toInitialize' };
    const hook = setup({ apiSdkRepositories: async name => ({ repositories: name === 'acme-payments' ? [given] : [] }) });
    await waitFor(() => expect(hook.result.current.repositories).toEqual([
      { key: 'github payments-team/acme-payments-sdk-dotnet', text: '.NET · à initialiser', repository: 'payments-team/acme-payments-sdk-dotnet', address: null, pullRequest: null, initialise: null }]));
    hook.rerender({ name: 'acme-orders' });
    await waitFor(() => expect(hook.result.current.lines).not.toBeNull());
    expect(hook.result.current.repositories).toEqual([]);
    hook.unmount();
    const refused = setup({ apiSdkRepositories: async () => Promise.reject(new FoundryRefusal('unavailable', 'SdkRepositoryForgeUnavailable')) });
    await waitFor(() => expect(refused.result.current.lines).not.toBeNull());
    expect(refused.result.current.repositories).toEqual([]);
    expect(refused.onRefusal).not.toHaveBeenCalled();
    refused.unmount();
  });

  it('drops the SDK repositories of an API read after the panel was left', async () => {
    let answer!: (value: { repositories: never[] }) => void;
    const hook = setup({ apiSdkRepositories: () => new Promise(resolve => { answer = resolve; }) });
    hook.unmount();
    await act(async () => answer({ repositories: [] }));
    expect(hook.result.current.repositories).toEqual([]);
  });

  it('initialises the repository of the owner team, then links its pull request (EP-007 AC-01)', async () => {
    const given = { api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'toInitialize', initializable: true };
    const hook = setup({ apiSdkRepositories: async () => ({ repositories: [given] }) });
    await waitFor(() => expect(hook.result.current.repositories[0]?.initialise).toBe('csharp'));
    const initialise = vi.spyOn(hook.api, 'initialiseSdkRepository');

    act(() => hook.result.current.initialise('csharp'));

    expect(hook.result.current.initialising).toBe(true);
    await waitFor(() => expect(hook.result.current.initialising).toBe(false));
    expect(initialise).toHaveBeenCalledWith('acme-payments', 'csharp');
    expect(hook.result.current.repositories).toEqual([{ key: 'github payments-team/acme-payments-sdk-dotnet', text: '.NET · initialisation en cours',
      repository: 'payments-team/acme-payments-sdk-dotnet', address: null, pullRequest: 'https://github.com/payments-team/acme-payments-sdk-dotnet/pull/1', initialise: null }]);
    expect(hook.onRefusal).toHaveBeenCalledWith(null);
    hook.unmount();
  });

  it('shows the refusal of an initialisation and keeps the repository to initialise (EP-007 AC-05)', async () => {
    const given = { api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'toInitialize', initializable: true };
    const refusal = new FoundryRefusal('reserved', 'SdkInitialisationReservedToOwnerTeam', ['acme-payments']);
    const hook = setup({ apiSdkRepositories: async () => ({ repositories: [given] }), initialiseSdkRepository: async () => Promise.reject(refusal) });
    await waitFor(() => expect(hook.result.current.repositories).toHaveLength(1));

    act(() => hook.result.current.initialise('csharp'));

    await waitFor(() => expect(hook.result.current.initialising).toBe(false));
    expect(hook.onRefusal).toHaveBeenLastCalledWith(expect.objectContaining({ reason: 'SdkInitialisationReservedToOwnerTeam' }));
    expect(hook.result.current.repositories[0]?.initialise).toBe('csharp');
    hook.unmount();
  });

  it('reads the repositories again after a refusal, so that the tab says where they stand now (EP-007 AC-04)', async () => {
    const given = { api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'toInitialize', initializable: true };
    const autonomous = { ...given, state: 'autonomous', contract: '2.3.0', initializable: false };
    let reads = 0;
    const refusal = new FoundryRefusal('initialised', 'SdkRepositoryAlreadyInitialised', ['payments-team/acme-payments-sdk-dotnet', '2.3.0']);
    const hook = setup({ apiSdkRepositories: async () => ({ repositories: [reads++ === 0 ? given : autonomous] }), initialiseSdkRepository: async () => Promise.reject(refusal) });
    await waitFor(() => expect(hook.result.current.repositories[0]?.initialise).toBe('csharp'));

    act(() => hook.result.current.initialise('csharp'));

    await waitFor(() => expect(hook.result.current.repositories[0]?.initialise).toBeNull());
    expect(hook.onRefusal).toHaveBeenLastCalledWith(expect.objectContaining({ reason: 'SdkRepositoryAlreadyInitialised' }));
    expect(reads).toBe(2);
    hook.unmount();
  });

  it('drops the answer of an initialisation that arrives after the panel was left', async () => {
    let answer!: (value: { repositories: never[] }) => void;
    const hook = setup({ initialiseSdkRepository: () => new Promise(resolve => { answer = resolve; }) });
    await waitFor(() => expect(hook.result.current.lines).not.toBeNull());
    act(() => hook.result.current.initialise('csharp'));
    hook.unmount();
    await act(async () => answer({ repositories: [] }));
    expect(hook.result.current.initialising).toBe(true);
  });
});

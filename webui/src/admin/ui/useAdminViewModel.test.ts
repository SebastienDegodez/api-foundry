import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type AiProviders, type AiUsage } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useAdminViewModel, type AdminViewModelInput } from './useAdminViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.back': 'Back to {0}',
  'ui.admin.providers.how.copilot-cli': 'Set COPILOT_GITHUB_TOKEN',
  'ui.admin.providers.tokenFrom': 'Token from environment {0}',
  'ui.admin.providers.keyFrom': 'Key from file {0}',
  'ui.admin.providers.noKey': 'No key',
  'ui.admin.providers.allSpaces': 'All spaces',
  'ui.admin.providers.noSpace': 'No space',
  'ui.admin.usage.calls': 'Calls over {0} days',
  'ui.admin.usage.none': 'No call over {0} days',
  'ui.admin.usage.unreadable': 'Not read: {0}',
  'ui.refusal.NotAdministrator': 'Administrators only',
  'ui.sdk.language.csharp': '.NET',
  'ui.sdk.language.python': 'Python',
  'ui.admin.sdk.field': 'Dépôt SDK {0}',
  'ui.admin.sdk.noLanguage': 'Aucun langage',
  'ui.sdk.state.toInitialize': 'à initialiser',
  'ui.setup.forge.github': 'GitHub',
  'ui.setup.forge.azure-devops': 'Azure DevOps',
  'ui.admin.sdk.none': 'Aucun dépôt',
  'ui.refusal.SdkRepositoryRightMissing': 'Droit manquant : {0}'
};

const openAi = { provider: 'openai', model: 'gpt-4o-mini', endpoint: 'https://api.openai.com/v1',
  credential: '/var/run/secrets/openai/key', everySpace: false, spaces: ['acme-payments'] };
const providers: AiProviders = { providers: [openAi] };
const usage: AiUsage = {
  days: 30, providers: [{ provider: 'openai', calls: 12 }, { provider: 'openai', calls: 3 }], unreadable: [], listed: true,
  latest: [
    { teamSpace: 'acme-payments', at: '2026-12-04T09:00:00Z', provider: 'openai', model: 'gpt-4o-mini', skill: 'examples', input: 'POST /payments', score: '0.92' },
    { teamSpace: 'acme-payments', at: '2026-12-04T09:00:00Z', provider: 'openai', model: 'gpt-4o-mini', skill: 'examples', input: 'POST /payments', score: '0.92' }]
};

// A promise the test settles when it wants, to make an answer arrive late or out of order.
function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<AdminViewModelInput> = {}) {
  const onBack = vi.fn();
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ aiProviders: async () => providers, aiUsage: async () => usage, ...overrides });
  const hook = renderHook((props: Partial<AdminViewModelInput>) => useAdminViewModel({ api, labels, teamSpace: 'acme-payments', onBack, onRefusal, ...input, ...props }), { initialProps: {} });
  return { ...hook, api, onBack, onRefusal };
}

const ready = (hook: ReturnType<typeof setup>) => waitFor(() => expect(hook.result.current.calls).not.toBeNull());

describe('useAdminViewModel', () => {
  it('shows nothing of the zones until Foundry answers', () => {
    const hook = setup({ aiProviders: () => new Promise(() => {}), aiUsage: () => new Promise(() => {}) });
    expect(hook.result.current.providers).toBeNull();
    expect(hook.result.current.usage).toBeNull();
    expect(hook.result.current.calls).toBeNull();
  });

  it('writes the providers with the known ones not configured, where each secret comes from and the spaces it serves', async () => {
    const hook = setup();
    await ready(hook);
    expect(hook.result.current.providers).toEqual([
      { key: '0 copilot-cli', configured: false, name: 'GitHub Copilot CLI', model: null, endpoint: '', credential: '', how: 'Set COPILOT_GITHUB_TOKEN', enabledFor: '—' },
      { key: '1 openai', configured: true, name: 'openai', model: 'gpt-4o-mini', endpoint: 'https://api.openai.com/v1',
        credential: 'Key from file /var/run/secrets/openai/key', how: '', enabledFor: 'acme-payments' }]);
  });

  it('never carries more of a secret than where it comes from', async () => {
    const hook = setup({ aiProviders: async () => ({ providers: [{ ...openAi, secret: 'sk-live-123', apiKey: 'sk-live-456' } as never] }) });
    await ready(hook);
    expect(JSON.stringify(hook.result.current)).not.toContain('sk-live');
  });

  it('writes the usage per provider and the latest calls, keyed by position so that two identical rows both show', async () => {
    const hook = setup();
    await ready(hook);
    expect(hook.result.current.usage).toEqual({ callsHeading: 'Calls over 30 days', empty: null, unlisted: false, unreadable: null,
      rows: [{ key: '0 openai', name: 'openai', calls: 12 }, { key: '1 openai', name: 'openai', calls: 3 }] });
    const rows = hook.result.current.calls?.rows ?? [];
    expect(rows.map(row => row.key)).toEqual(['0', '1']);
    expect(rows[0]).toMatchObject({ teamSpace: 'acme-payments', name: 'openai', model: 'gpt-4o-mini', skill: 'examples', score: '0.92', input: 'POST /payments' });
    expect(rows[0]?.when).toMatch(/2026|26/);
  });

  it('writes the time of a call in the language given', async () => {
    const english = setup({}, { language: 'en' });
    const french = setup({}, { language: 'fr' });
    await ready(english);
    await ready(french);
    expect(english.result.current.calls?.rows[0]?.when).not.toBe(french.result.current.calls?.rows[0]?.when);
  });

  it('says that no call was kept, and which journals could not be read', async () => {
    const hook = setup({ aiUsage: async () => ({ days: 30, providers: [], latest: [], unreadable: ['a-team', 'b-team'], listed: false }) });
    await ready(hook);
    expect(hook.result.current.usage).toEqual({ callsHeading: 'Calls over 30 days', rows: [], empty: 'No call over 30 days', unlisted: true, unreadable: 'Not read: a-team, b-team' });
    expect(hook.result.current.calls).toEqual({ empty: 'No call over 30 days', rows: [] });
  });

  it('links back to the Context of the team space only once it is known, never changing the address', async () => {
    const hook = setup({}, { teamSpace: '' });
    await ready(hook);
    expect(hook.result.current.back).toBeNull();
    hook.rerender({ teamSpace: 'acme-payments' });
    const event = { preventDefault: vi.fn() };
    expect(hook.result.current.back?.text).toBe('Back to acme-payments');
    hook.result.current.back?.open(event);
    expect(event.preventDefault).toHaveBeenCalledTimes(1);
    expect(hook.onBack).toHaveBeenCalledTimes(1);
  });

  it('reports the refusal of a reading and keeps the other zones shown', async () => {
    const hook = setup({ aiProviders: async () => { throw new FoundryRefusal('Forbidden', 'NotAdministrator', []); } });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Forbidden', reason: 'NotAdministrator', parameters: [] }));
    await ready(hook);
    expect(hook.result.current.providers).toBeNull();
    expect(hook.result.current.usage).not.toBeNull();
    expect(hook.onRefusal).toHaveBeenCalledTimes(1);
  });

  it('shows a refusal of the usage with the providers still shown', async () => {
    const hook = setup({ aiUsage: async () => { throw new Error('Down'); } });
    await waitFor(() => expect(hook.result.current.providers).not.toBeNull());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Down' }));
    expect(hook.result.current.usage).toBeNull();
    expect(hook.result.current.calls).toBeNull();
  });

  it('ignores every answer that comes after the screen was left, and the refusal of a reading too', async () => {
    const providersLate = deferred<AiProviders>();
    const usageLate = deferred<AiUsage>();
    const hook = setup({ aiProviders: () => providersLate.promise, aiUsage: () => usageLate.promise });
    hook.unmount();
    await act(async () => {
      providersLate.reject(new Error('late'));
      usageLate.resolve(usage);
    });
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });

  it('starts again without what it read for a new API, and drops the answers of the first', async () => {
    const first = { providers: deferred<AiProviders>(), usage: deferred<AiUsage>() };
    const hook = setup({ aiProviders: () => first.providers.promise, aiUsage: () => first.usage.promise });
    const other = fakeFoundryApi({ aiProviders: async () => ({ providers: [] }), aiUsage: async () => ({ ...usage, days: 7, providers: [], latest: [] }) });
    hook.rerender({ api: other });
    await waitFor(() => expect(hook.result.current.usage?.callsHeading).toBe('Calls over 7 days'));
    await act(async () => {
      first.providers.resolve(providers);
      first.usage.resolve(usage);
    });
    expect(hook.result.current.usage?.callsHeading).toBe('Calls over 7 days');
    expect(hook.result.current.providers?.map(row => row.configured)).toEqual([false, false]);
  });

  it('drops what a previous API showed while the next one is read', async () => {
    const hook = setup();
    await ready(hook);
    const wait = deferred<AiUsage>();
    hook.rerender({ api: fakeFoundryApi({ aiProviders: () => new Promise(() => {}), aiUsage: () => wait.promise }) });
    expect(hook.result.current.providers).toBeNull();
    expect(hook.result.current.usage).toBeNull();
  });

  describe('the SDK repositories (EP-007)', () => {
    const given = { api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'toInitialize' };
    const catalogue = async () => ({ apis: [{ name: 'acme-payments' }, { name: 'acme-orders' }], verifiedAt: null, ageMinutes: null, stale: false, protocols: [], recentChanges: [] } as never);
    const submit = { preventDefault: vi.fn() } as never;

    it('offers no setting to a person Foundry refuses them to (AC-04), without a second refusal', async () => {
      const hook = setup({ sdkRepositories: async () => Promise.reject(new FoundryRefusal('no', 'NotAnAdministrator')), catalogue });
      await ready(hook);
      expect(hook.result.current.sdk).toBeNull();
      expect(hook.onRefusal).not.toHaveBeenCalled();
      hook.unmount();
    });

    it('lists the repositories given and offers the APIs of the catalogue, the first chosen (AC-01)', async () => {
      const hook = setup({ sdkRepositories: async () => ({ repositories: [given] }), catalogue });
      await waitFor(() => expect(hook.result.current.sdk?.apis).toEqual(['acme-orders', 'acme-payments']));
      expect(hook.result.current.sdk).toMatchObject({ api: 'acme-orders', repository: '', giving: false, refusal: null, empty: null,
        rows: [{ key: 'github payments-team/acme-payments-sdk-dotnet', api: 'acme-payments', language: '.NET', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'à initialiser' }] });
      hook.unmount();
    });

    it('gives the repository typed for the API chosen, then shows what Foundry answers', async () => {
      const giveSdkRepository = vi.fn(async () => ({ repositories: [given] }));
      const hook = setup({ sdkRepositories: async () => ({ repositories: [] }), catalogue, giveSdkRepository });
      await waitFor(() => expect(hook.result.current.sdk?.empty).toBe('Aucun dépôt'));
      act(() => hook.result.current.sdk!.chooseApi('acme-payments'));
      act(() => hook.result.current.sdk!.typeRepository(' payments-team/acme-payments-sdk-dotnet '));
      act(() => hook.result.current.sdk!.give(submit));
      expect(hook.result.current.sdk?.giving).toBe(true);
      await waitFor(() => expect(hook.result.current.sdk?.giving).toBe(false));
      expect(giveSdkRepository).toHaveBeenCalledWith('acme-payments', 'csharp', { forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet' });
      expect(hook.result.current.sdk).toMatchObject({ repository: '', empty: null, refusal: null });
      expect(hook.result.current.sdk?.rows.map(row => row.repository)).toEqual(['payments-team/acme-payments-sdk-dotnet']);
      hook.unmount();
    });

    it('gives a repository of the forge chosen, which names its repositories its own way, and keeps the forge for the next one', async () => {
      const giveSdkRepository = vi.fn(async () => ({ repositories: [given] }));
      const hook = setup({ sdkRepositories: async () => ({ repositories: [] }), catalogue, giveSdkRepository });
      await waitFor(() => expect(hook.result.current.sdk?.apis.length).toBe(2));
      expect(hook.result.current.sdk).toMatchObject({ forge: 'github', example: 'payments-team/acme-payments-sdk-dotnet',
        forges: [{ value: 'github', name: 'GitHub' }, { value: 'azure-devops', name: 'Azure DevOps' }] });
      act(() => hook.result.current.sdk!.chooseForge('azure-devops'));
      expect(hook.result.current.sdk?.example).toBe('contoso/Payments/acme-payments-sdk-dotnet');
      act(() => hook.result.current.sdk!.typeRepository('contoso/Payments/acme-payments-sdk-dotnet'));
      act(() => hook.result.current.sdk!.give(submit));
      await waitFor(() => expect(hook.result.current.sdk?.giving).toBe(false));
      expect(giveSdkRepository).toHaveBeenCalledWith('acme-orders', 'csharp', { forge: 'azure-devops', repository: 'contoso/Payments/acme-payments-sdk-dotnet' });
      expect(hook.result.current.sdk).toMatchObject({ forge: 'azure-devops', repository: '' });
      hook.unmount();
    });

    it('gives a Python repository, on GitHub alone, whatever the forge chosen for .NET (AC-01)', async () => {
      const giveSdkRepository = vi.fn(async () => ({ repositories: [given] }));
      const hook = setup({ sdkRepositories: async () => ({ repositories: [] }), catalogue, giveSdkRepository });
      await waitFor(() => expect(hook.result.current.sdk?.apis.length).toBe(2));
      expect(hook.result.current.sdk).toMatchObject({ language: 'csharp', field: 'Dépôt SDK .NET', noLanguage: null,
        languages: [{ value: 'csharp', name: '.NET' }, { value: 'python', name: 'Python' }] });
      act(() => hook.result.current.sdk!.chooseForge('azure-devops'));
      act(() => hook.result.current.sdk!.chooseLanguage('python'));
      expect(hook.result.current.sdk).toMatchObject({ language: 'python', field: 'Dépôt SDK Python', forge: 'github', example: 'payments-team/acme-payments-sdk-python' });
      expect(hook.result.current.sdk?.forges.map(offered => offered.value)).toEqual(['github']);
      act(() => hook.result.current.sdk!.typeRepository('payments-team/acme-payments-sdk-python'));
      act(() => hook.result.current.sdk!.give(submit));
      await waitFor(() => expect(hook.result.current.sdk?.giving).toBe(false));
      expect(giveSdkRepository).toHaveBeenCalledWith('acme-orders', 'python', { forge: 'github', repository: 'payments-team/acme-payments-sdk-python' });
    });

    it('offers no language the instance does not offer (AC-05)', async () => {
      const clientGenerator = async () => ({ generator: 'Kiota', version: '1.40.0', languages: [] });
      const hook = setup({ sdkRepositories: async () => ({ repositories: [] }), catalogue, clientGenerator });
      await waitFor(() => expect(hook.result.current.sdk?.noLanguage).toBe('Aucun langage'));
      expect(hook.result.current.sdk).toMatchObject({ languages: [], language: '', forges: [] });
    });

    it('keeps the language an API has a repository in, to give it again, whatever the instance offers', async () => {
      const clientGenerator = async () => ({ generator: 'Kiota', version: '1.40.0', languages: [{ language: 'python' }] } as never);
      const hook = setup({ sdkRepositories: async () => ({ repositories: [given] }), catalogue, clientGenerator });
      await waitFor(() => expect(hook.result.current.sdk).toMatchObject({ api: 'acme-orders', languages: [{ value: 'python', name: 'Python' }] }));
      act(() => hook.result.current.sdk!.chooseApi('acme-payments'));
      expect(hook.result.current.sdk?.languages.map(offered => offered.value)).toEqual(['csharp', 'python']);
    });

    it('writes the refusal of a gift in the person\'s language and keeps what was typed (AC-02)', async () => {
      const giveSdkRepository = vi.fn(async () => Promise.reject(new FoundryRefusal('Missing right', 'SdkRepositoryRightMissing', ['workflows: write'])));
      const hook = setup({ sdkRepositories: async () => ({ repositories: [] }), catalogue, giveSdkRepository });
      await waitFor(() => expect(hook.result.current.sdk?.apis.length).toBe(2));
      act(() => hook.result.current.sdk!.typeRepository('payments-team/acme-payments-sdk-java'));
      act(() => hook.result.current.sdk!.give(submit));
      await waitFor(() => expect(hook.result.current.sdk?.refusal).toBe('Droit manquant : workflows: write'));
      expect(hook.result.current.sdk).toMatchObject({ giving: false, repository: 'payments-team/acme-payments-sdk-java', rows: [] });
      hook.unmount();
    });

    it('drops the answer of a gift that comes after the screen was left', async () => {
      const answer = deferred<{ repositories: typeof given[] }>();
      const failure = deferred<{ repositories: typeof given[] }>();
      const giveSdkRepository = vi.fn().mockReturnValueOnce(answer.promise).mockReturnValueOnce(failure.promise);
      const hook = setup({ sdkRepositories: async () => ({ repositories: [] }), catalogue, giveSdkRepository });
      await waitFor(() => expect(hook.result.current.sdk?.apis.length).toBe(2));
      act(() => hook.result.current.sdk!.typeRepository('payments-team/acme-payments-sdk-dotnet'));
      act(() => hook.result.current.sdk!.give(submit));
      act(() => hook.result.current.sdk!.give(submit));
      hook.unmount();
      await act(async () => { answer.resolve({ repositories: [given] }); failure.reject(new Error('late')); });
      expect(hook.result.current.sdk?.rows).toEqual([]);
      expect(hook.result.current.sdk?.giving).toBe(true);
    });

    it('offers no API while the catalogue cannot be read', async () => {
      const hook = setup({ sdkRepositories: async () => ({ repositories: [] }), catalogue: async () => Promise.reject(new Error('down')) });
      await waitFor(() => expect(hook.result.current.sdk).not.toBeNull());
      expect(hook.result.current.sdk).toMatchObject({ apis: [], api: '' });
      hook.unmount();
    });
  });
});

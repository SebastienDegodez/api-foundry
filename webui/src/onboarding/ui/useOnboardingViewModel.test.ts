import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type RepositoryContracts, type TeamSetup } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useOnboardingViewModel, type OnboardingViewModelInput } from './useOnboardingViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.settings.missing': 'Right missing in {0}',
  'ui.setup.forge.github': 'GitHub',
  'ui.setup.forge.azure-devops': 'Azure DevOps',
  'ui.setup.contracts.found': '{0} contracts found',
  'ui.setup.contracts.none': 'No contract found',
  'ui.setup.contracts.truncated': '{0} did not list every file',
  'ui.setup.delivery.pullRequests': 'Pull requests on {0}',
  'ui.setup.microcks.connected': 'Connected to {0}',
  'ui.setup.traffic.token': 'issued later'
};

const recorded = (overrides: Partial<TeamSetup> = {}): TeamSetup => ({ teamSpace: 'acme-payments', firstLaunch: true, withoutMicrocks: false, manageable: false, ...overrides });

// A promise the test settles when it wants, to make an answer arrive late or out of order.
function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>(done => { resolve = done; });
  return { promise, resolve };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<OnboardingViewModelInput> = {}) {
  const callbacks = { onFinished: vi.fn(), onSkip: vi.fn(), onRefusal: vi.fn() };
  const api = fakeFoundryApi(overrides);
  const hook = renderHook(() => useOnboardingViewModel({
    api, labels, setup: recorded(), location: { protocol: 'https:', hostname: 'foundry.preprod.local' }, ...callbacks, ...input
  }));
  return { ...hook, ...callbacks };
}

describe('useOnboardingViewModel', () => {
  it('#879: lets any contributor run the first launch, and only who manages the settings run it again', () => {
    const missing = (read: Partial<TeamSetup>) => setup({}, { setup: recorded(read) }).result.current.missingRight;
    expect(missing({ firstLaunch: true, manageable: false })).toBeNull();
    expect(missing({ firstLaunch: false, manageable: false })).toBe('Right missing in acme-payments');
    expect(missing({ firstLaunch: false, manageable: true })).toBeNull();
    expect(setup({}, { setup: null }).result.current.missingRight).toBeNull();
  });

  it('#914: writes the space as the page does, its name with its identifier', () => {
    const named = setup({}, { setup: recorded({ firstLaunch: false, manageable: false }), written: (space: string) => `Paiements · ${space}` }).result.current;
    expect([named.spaceName, named.missingRight]).toEqual(['Paiements · acme-payments', 'Right missing in Paiements · acme-payments']);
  });

  it('starts from what an earlier first launch recorded, and from the defaults otherwise', () => {
    const earlier = setup({}, { setup: recorded({ forge: 'azure-devops', repository: 'contoso/Payments/order-api', delivery: 'zip', microcksUrl: 'https://microcks.acme.test' }) });
    expect(earlier.result.current.contracts.forge.value).toBe('azure-devops');
    expect(earlier.result.current.contracts.repository.placeholder).toBe('contoso/Payments/order-api');
    expect(earlier.result.current.delivery.value).toBe('zip');
    expect(earlier.result.current.microcks.connected).toBe('Connected to https://microcks.acme.test');

    const first = setup({}, { setup: null });
    expect(first.result.current.spaceName).toBe('');
    expect(first.result.current.contracts.files.value).toBe('**/openapi.{yaml,json}');
    expect(first.result.current.delivery).toMatchObject({ value: 'pull-requests', install: null, askAdministrator: true });
    expect(first.result.current.microcks.connected).toBeNull();
    expect(first.result.current.traffic.collector).toBe('endpoint: https://foundry.preprod.local:4318\nheaders:\n  x-foundry-token: <issued later>');
  });

  it('counts the contract files when a field is committed, says when the forge truncated the list, and clears the refusal', async () => {
    const repositoryContracts = vi.fn(async (): Promise<RepositoryContracts> => ({ count: 3, paths: [], truncated: true }));
    const hook = setup({ repositoryContracts });
    act(() => hook.result.current.contracts.repository.setValue(' payments/order-api '));
    act(() => hook.result.current.contracts.repository.commit());
    await waitFor(() => expect(hook.result.current.contracts.found).toEqual({ text: '3 contracts found', some: true }));
    expect(repositoryContracts).toHaveBeenCalledWith({ forge: 'github', repository: 'payments/order-api', files: '**/openapi.{yaml,json}' });
    expect(hook.result.current.contracts.truncated).toBe('GitHub did not list every file');
    expect(hook.onRefusal).toHaveBeenLastCalledWith(null);

    act(() => hook.result.current.contracts.repository.commit());
    expect(repositoryContracts).toHaveBeenCalledTimes(1);
    act(() => hook.result.current.contracts.repository.setValue(''));
    act(() => hook.result.current.contracts.repository.commit());
    expect(hook.result.current.contracts.found).toBeNull();
    expect(repositoryContracts).toHaveBeenCalledTimes(1);
  });

  it('counts again on the forge picked, and keeps only the count asked last', async () => {
    const first = deferred<RepositoryContracts>();
    const second = deferred<RepositoryContracts>();
    const answers = [first, second];
    const hook = setup({ repositoryContracts: () => answers.shift()!.promise }, { setup: recorded({ repository: 'contoso/Payments/order-api' }) });
    act(() => hook.result.current.contracts.files.setValue('**/openapi.yaml'));
    act(() => hook.result.current.contracts.files.commit());
    act(() => hook.result.current.contracts.forge.choose('azure-devops'));
    await act(async () => second.resolve({ count: 0, paths: [], truncated: false }));
    await act(async () => first.resolve({ count: 5, paths: [], truncated: false }));
    expect(hook.result.current.contracts.found).toEqual({ text: 'No contract found', some: false });
    expect(hook.result.current.delivery.pullRequests.text).toBe('Pull requests on Azure DevOps');
    expect(hook.result.current.delivery.askAdministrator).toBe(false);
  });

  it('connects Microcks only with an address and a service account, and records it with the choices', async () => {
    const setUpTeamSpace = vi.fn(async () => recorded({ firstLaunch: false }));
    const hook = setup({ setUpTeamSpace }, { setup: recorded({ repository: 'payments/order-api' }) });
    act(() => hook.result.current.microcks.connect());
    expect(hook.result.current.microcks.connected).toBeNull();
    act(() => hook.result.current.microcks.url.setValue(' https://microcks.preprod.local'));
    act(() => hook.result.current.microcks.connect());
    expect(hook.result.current.microcks.connected).toBe('Connected to https://microcks.preprod.local');
    act(() => hook.result.current.finish());
    await waitFor(() => expect(hook.onFinished).toHaveBeenCalledWith(recorded({ firstLaunch: false })));
    expect(setUpTeamSpace).toHaveBeenCalledWith({ forge: 'github', repository: 'payments/order-api', contractFiles: '**/openapi.{yaml,json}',
      delivery: 'pull-requests', microcks: { address: 'https://microcks.preprod.local', serviceAccount: 'foundry-reader' } });
    expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
  });

  it('records no Microcks once skipped, and shows a refusal in the shell without finishing', async () => {
    const setUpTeamSpace = vi.fn(async () => { throw new FoundryRefusal('Repository missing', 'RepositoryMissing'); });
    const hook = setup({ setUpTeamSpace }, { setup: recorded({ microcksUrl: 'https://microcks.acme.test' }) });
    act(() => hook.result.current.microcks.skip());
    act(() => hook.result.current.finish());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'RepositoryMissing' })));
    expect(setUpTeamSpace).toHaveBeenCalledWith(expect.objectContaining({ microcks: null }));
    expect(hook.onFinished).not.toHaveBeenCalled();
  });

  it('offers the installation of the GitHub App when the instance names it, for pull requests on GitHub only', () => {
    const hook = setup({}, { setup: recorded({ gitHubAppInstallation: 'https://github.com/apps/foundry/installations/new' }) });
    expect(hook.result.current.delivery).toMatchObject({ install: 'https://github.com/apps/foundry/installations/new', askAdministrator: false });
    act(() => hook.result.current.delivery.choose('zip'));
    expect(hook.result.current.delivery).toMatchObject({ install: null, askAdministrator: false });
  });
});

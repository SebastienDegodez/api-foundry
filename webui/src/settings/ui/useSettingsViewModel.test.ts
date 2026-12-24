import { act, renderHook, waitFor } from '@testing-library/react';
import { createElement, useLayoutEffect } from 'react';
import { describe, expect, it, vi } from 'vitest';
import {
  FoundryRefusal,
  type DivergenceFollowUps,
  type MicrocksConnection,
  type StorageConnection,
  type OpenedPullRequest,
  type SpaceSettings,
  type TeamFolder,
  type TeamFolderChange
} from '../../shared/kernel/foundry';
import type { SettingsGateway } from '../application/SettingsGateway';
import { aTeamFolderChange, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { withoutAct } from '../../testing/withoutAct';
import { useSettingsViewModel, type SettingsViewModelInput } from './useSettingsViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.settings.intro': 'Settings of {0}', 'ui.settings.missing': 'Right missing in {0}',
  'ui.settings.unchanged': 'Nothing changed',
  'ui.settings.mode.alert-pr-on-demand': 'Alert, pull request on demand',
  'ui.settings.mode.alert-pr-on-demand.hint': 'Foundry alerts',
  'ui.settings.mode.alert-and-pr': 'Alert and pull request',
  'ui.settings.mode.alert-and-pr.hint': 'Foundry alerts and proposes',
  'ui.settings.mode.pr-only': 'Pull request only',
  'ui.settings.mode.pr-only.hint': 'Foundry proposes',
  'ui.settings.update.on-demand': 'On demand',
  'ui.settings.treatment.signal': 'Signal',
  'ui.settings.treatment.ignore': 'Ignore',
  'ui.settings.noOverride': 'No API overrides it',
  'ui.settings.outputs.branch': 'a branch and a pull request',
  'ui.settings.outputs.notAllowed': 'not allowed',
  'ui.settings.language.fr': 'Français',
  'ui.settings.language.en': 'English',
  'ui.settings.language.invalid': '« {0} » is not a language of Foundry',
  'ui.settings.retention.invalid': '« {0} » is not between {1} and {2}',
  'ui.settings.retention.hint': 'Between {0} and {1} days',
  'ui.settings.microcks.reachable': 'Reachable',
  'ui.settings.microcks.unreachable': 'Unreachable',
  'ui.settings.microcks.checking': 'Checking',
  'ui.settings.microcks.unknown': 'Unknown',
  'ui.settings.microcks.none': 'None',
  'ui.settings.database.reachable': 'Reachable',
  'ui.settings.database.unavailable': 'Database unavailable',
  'ui.settings.database.checking': 'Checking',
  'ui.settings.database.mode.postgresql': 'PostgreSQL',
  'ui.context.open': 'Open PR on {0}',
  'ui.refusal.PrLanguageNotSupported': 'The language {0} is not supported',
  'ui.refusal.RetentionDaysInvalid': 'Retention out of range',
  'ui.refusal.NotYours': 'Not yours: {0}'
};

const settings = (overrides: Partial<SpaceSettings> = {}): SpaceSettings => ({
  language: 'fr', languageValid: true, retentionDays: '30', retentionValid: true, retentionMinimum: 1, retentionMaximum: 90, manageable: true, ...overrides
});
const folder = (overrides: Partial<TeamFolder> = {}): TeamFolder => ({
  dictionaries: [], confidenceThreshold: '0.80', confidenceThresholdValid: true,
  repositories: [{ forge: 'github', name: 'acme/payments' }, { forge: 'azure-devops', name: 'contoso/Payments/order-api' }], ...overrides
});
const followUps = (overrides: Partial<DivergenceFollowUps> = {}): DivergenceFollowUps => ({
  mode: 'alert-and-pr', update: 'on-demand', rules: [{ rule: 'value-outside-enum', treatment: 'signal' }, { rule: 'extra-field', treatment: 'ignore' }],
  apis: [{ apiName: 'Order API', apiVersion: '1.3', mode: 'pr-only' }], followUps: [], alerts: 0, ...overrides
});
const connection = (overrides: Partial<MicrocksConnection> = {}): MicrocksConnection => ({
  configured: true, url: 'https://microcks.acme.test', serviceAccount: 'foundry-reader', reachable: true, ...overrides
});
const storage = (overrides: Partial<StorageConnection> = {}): StorageConnection => ({ mode: 'postgresql', reachable: true, ...overrides });
const opened = (n = 11): OpenedPullRequest => ({ address: `https://github.com/acme/payments/pull/${n}`, branch: `foundry/settings-${n}` });

// A promise the test settles when it wants, to make an answer arrive late or out of order.
function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<SettingsViewModelInput> = {}) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({
    divergenceFollowUps: async () => followUps(), teamFolder: async () => folder(), spaceSettings: async () => settings(),
    microcksConnection: async () => connection(), storageConnection: async () => storage(), ...overrides
  });
  const hook = renderHook((props: Partial<SettingsViewModelInput>) => useSettingsViewModel({
    api, labels, teamSpace: 'acme-payments', onRefusal, ...input, ...props
  }), { initialProps: {} });
  return { ...hook, api, onRefusal };
}

type Hook = ReturnType<typeof setup>;
const ready = (hook: Hook) => waitFor(() => expect(hook.result.current.save.disabled).toBe(false));
const previewed = async (hook: Hook) => {
  await ready(hook);
  act(() => hook.result.current.retention.setValue('14'));
  act(() => hook.result.current.save.run());
  await waitFor(() => expect(hook.result.current.change).not.toBeNull());
};

describe('useSettingsViewModel', () => {
  it('tells who does not manage the settings the missing right, and lets them change nothing', async () => {
    const hook = setup({ spaceSettings: async () => settings({ manageable: false }) });
    await ready(hook);
    const { missingRight, language, retention } = hook.result.current;
    expect(missingRight).toBe('Right missing in acme-payments');
    expect([language.value, language.disabled, retention.value, retention.disabled]).toEqual(['fr', true, '30', true]);
  });

  it('names no missing right to who manages the settings, nor before they are read', async () => {
    const hook = setup();
    expect(hook.result.current.missingRight).toBeNull();
    await ready(hook);
    expect(hook.result.current.missingRight).toBeNull();
  });

  it('reads the four zones and writes their rows', async () => {
    const hook = setup();
    await ready(hook);
    await waitFor(() => expect(hook.result.current.divergences).not.toBeNull());
    const vm = hook.result.current;
    expect(vm.intro).toBe('Settings of acme-payments');
    expect(vm.divergences?.modes.map(mode => [mode.mode, mode.checked, mode.name, mode.hintId])).toEqual([
      ['alert-pr-on-demand', false, 'Alert, pull request on demand', 'mode-alert-pr-on-demand-hint'],
      ['alert-and-pr', true, 'Alert and pull request', 'mode-alert-and-pr-hint'],
      ['pr-only', false, 'Pull request only', 'mode-pr-only-hint']]);
    expect(vm.divergences?.overrides).toEqual([{ key: 'Order API 1.3', api: 'Order API 1.3', mode: 'Pull request only' }]);
    expect(vm.divergences?.noOverride).toBeNull();
    expect(vm.divergences?.update).toBe('On demand');
    expect(vm.divergences?.rules.map(rule => [rule.rule, rule.treatment, rule.treatmentText])).toEqual([
      ['value-outside-enum', 'signal', 'Signal'], ['extra-field', 'ignore', 'Ignore']]);
    expect(vm.outputs).toEqual({ github: true, zip: true, githubHint: 'a branch and a pull request', target: 'acme/payments',
      azure: { offered: true, hint: 'a branch and a pull request' } });
    expect(vm.language).toMatchObject({ value: 'fr', disabled: false, blankOption: false, invalid: null, refused: null,
      options: [{ value: 'fr', text: 'Français' }, { value: 'en', text: 'English' }] });
    expect(vm.retention).toMatchObject({ value: '30', disabled: false, invalid: null, hint: 'Between 1 and 90 days' });
    expect(vm.microcks).toEqual({ status: 'reachable', statusText: 'Reachable', url: 'https://microcks.acme.test', account: 'foundry-reader', unreachable: false });
    expect(vm.change).toBeNull();
  });

  it('says no API overrides the mode, and offers only the ZIP, when the team space has none', async () => {
    const hook = setup({ divergenceFollowUps: async () => followUps({ apis: [] }), teamFolder: async () => folder({ repositories: [] }) });
    await waitFor(() => expect(hook.result.current.divergences).not.toBeNull());
    expect(hook.result.current.divergences?.noOverride).toBe('No API overrides it');
    expect(hook.result.current.outputs).toMatchObject({ github: false, target: '', azure: { offered: false, hint: 'not allowed' } });
  });

  it('keeps the screen disabled and empty, and refuses in the shell, when the settings cannot be read', async () => {
    const hook = setup({ spaceSettings: async () => { throw new FoundryRefusal('Not yours', 'NotYours', ['acme']); } });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotYours' })));
    expect(hook.result.current.save.disabled).toBe(true);
    expect(hook.result.current.language.disabled).toBe(true);
    expect(hook.result.current.retention.disabled).toBe(true);
    await waitFor(() => expect(hook.result.current.divergences).not.toBeNull());
  });

  it('says a language and a retention on disk that are not valid, and leaves the language blank', async () => {
    const hook = setup({ spaceSettings: async () => settings({ language: 'de', languageValid: false, retentionDays: '400', retentionValid: false }) });
    await ready(hook);
    expect(hook.result.current.language).toMatchObject({ value: '', blankOption: true, invalid: '« de » is not a language of Foundry' });
    expect(hook.result.current.retention).toMatchObject({ value: '400', invalid: '« 400 » is not between 1 and 90' });
  });

  describe('the database of the instance (#618 AC-04)', () => {
    it('is checking until Foundry answers, then says the database is unavailable when it does not answer', async () => {
      const answer = deferred<StorageConnection>();
      const hook = setup({ storageConnection: () => answer.promise });
      await ready(hook);
      expect(hook.result.current.database).toMatchObject({ status: 'checking', statusText: 'Checking', unavailable: false });
      await act(async () => answer.resolve(storage({ reachable: false })));
      expect(hook.result.current.database).toEqual({ status: 'unavailable', statusText: 'Database unavailable', mode: 'PostgreSQL', unavailable: true });
    });

    it('is unknown, with no refusal, when the question itself failed, and holds no other zone back', async () => {
      const hook = setup({ storageConnection: async () => { throw new Error('timeout'); } });
      await ready(hook);
      await waitFor(() => expect(hook.result.current.database.status).toBe('unknown'));
      expect(hook.onRefusal).not.toHaveBeenCalled();
      expect(hook.result.current.divergences).not.toBeNull();
    });
  });

  describe('the status of Microcks', () => {
    it('is checking until Foundry answers, then what it answered', async () => {
      const answer = deferred<MicrocksConnection>();
      const hook = setup({ microcksConnection: () => answer.promise });
      await ready(hook);
      expect(hook.result.current.microcks).toMatchObject({ status: 'checking', url: '', account: '' });
      await act(async () => answer.resolve(connection({ reachable: false })));
      expect(hook.result.current.microcks).toMatchObject({ status: 'unreachable', unreachable: true });
    });

    it('is unknown, with no refusal, when the question itself failed, and holds no other zone back', async () => {
      const hook = setup({ microcksConnection: async () => { throw new Error('timeout'); } });
      await ready(hook);
      await waitFor(() => expect(hook.result.current.microcks.status).toBe('unknown'));
      expect(hook.onRefusal).not.toHaveBeenCalled();
      expect(hook.result.current.divergences).not.toBeNull();
    });
  });

  describe('Save', () => {
    it('says nothing changed, previews nothing, and forgets the note when an input moves', async () => {
      const previewSpaceSettings = vi.fn(async () => aTeamFolderChange());
      const hook = setup({ previewSpaceSettings });
      await ready(hook);
      act(() => hook.result.current.save.run());
      expect(hook.result.current.save.unchanged).toBe('Nothing changed');
      expect(previewSpaceSettings).not.toHaveBeenCalled();
      act(() => hook.result.current.retention.setValue('14'));
      expect(hook.result.current.save.unchanged).toBeNull();
    });

    it('previews only what changed as the pull request it would open, with the first repository and the main branch', async () => {
      const previewSpaceSettings = vi.fn(async (): Promise<TeamFolderChange> => aTeamFolderChange({ path: '.foundry/config.yaml', branch: 'foundry/settings', addedLines: 1, removedLines: 1 }));
      const hook = setup({ previewSpaceSettings });
      await previewed(hook);
      expect(previewSpaceSettings).toHaveBeenCalledWith({ retentionDays: '14' });
      expect(hook.result.current.change).toMatchObject({
        chips: { target: 'acme/payments', base: 'main', branch: 'foundry/settings' },
        file: { path: '.foundry/config.yaml', added: '+1', removed: '−1' }
      });
      expect(hook.result.current.change?.pullRequest.target).toMatchObject({ value: 'github:acme/payments', openText: 'Open PR on GitHub', disabled: false });
      expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
    });

    it('shows the refusal of an unsupported language under the language, and in the shell, written again in another language', async () => {
      const refusal = new FoundryRefusal('Unsupported', 'PrLanguageNotSupported', ['de']);
      const hook = setup({ previewSpaceSettings: async () => { throw refusal; } });
      await ready(hook);
      act(() => hook.result.current.language.setValue('en'));
      act(() => hook.result.current.save.run());
      await waitFor(() => expect(hook.result.current.language.refused).toBe('The language de is not supported'));
      expect(hook.result.current.retention.refused).toBeNull();
      expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'PrLanguageNotSupported' }));
      hook.rerender({ labels: { ...labels, 'ui.refusal.PrLanguageNotSupported': 'La langue {0} n’est pas prise en charge' } });
      expect(hook.result.current.language.refused).toBe('La langue de n’est pas prise en charge');
    });

    it('shows the refusal of a retention out of range under the retention, and any other under the field that changed', async () => {
      let reason = 'RetentionDaysInvalid';
      const hook = setup({ previewSpaceSettings: async () => { throw new FoundryRefusal('Out of range', reason); } });
      await ready(hook);
      act(() => hook.result.current.retention.setValue('400'));
      act(() => hook.result.current.save.run());
      await waitFor(() => expect(hook.result.current.retention.refused).toBe('Retention out of range'));
      reason = 'ConfigurationNotEditable';
      act(() => hook.result.current.retention.setValue('30'));
      expect(hook.result.current.retention.refused).toBeNull();
      act(() => hook.result.current.language.setValue('en'));
      act(() => hook.result.current.save.run());
      await waitFor(() => expect(hook.result.current.language.refused).toBe('Out of range'));
      expect(hook.result.current.retention.refused).toBeNull();
    });

    it('drops a preview still loading when the retention is typed', async () => {
      const first = deferred<TeamFolderChange>();
      const hook = setup({ previewSpaceSettings: () => first.promise });
      await ready(hook);
      act(() => hook.result.current.retention.setValue('14'));
      act(() => hook.result.current.save.run());
      act(() => hook.result.current.retention.setValue('15'));
      await act(async () => first.resolve(aTeamFolderChange()));
      expect(hook.result.current.change).toBeNull();
      expect(hook.onRefusal).not.toHaveBeenCalledWith(null);
    });

    it('drops a preview still loading when the language is picked, and a refusal that comes late', async () => {
      const first = deferred<TeamFolderChange>();
      const hook = setup({ previewSpaceSettings: () => first.promise });
      await ready(hook);
      act(() => hook.result.current.retention.setValue('14'));
      act(() => hook.result.current.save.run());
      act(() => hook.result.current.language.setValue('en'));
      await act(async () => first.reject(new FoundryRefusal('Out of range', 'RetentionDaysInvalid')));
      expect(hook.result.current.retention.refused).toBeNull();
      expect(hook.onRefusal).not.toHaveBeenCalled();
    });

    it('shows the preview asked for last when two answer out of order', async () => {
      const first = deferred<TeamFolderChange>();
      const second = deferred<TeamFolderChange>();
      const answers = [first, second];
      const hook = setup({ previewSpaceSettings: () => answers.shift()!.promise });
      await ready(hook);
      act(() => hook.result.current.retention.setValue('14'));
      act(() => hook.result.current.save.run());
      act(() => hook.result.current.save.run());
      await act(async () => second.resolve(aTeamFolderChange({ branch: 'foundry/second' })));
      await act(async () => first.resolve(aTeamFolderChange({ branch: 'foundry/first' })));
      expect(hook.result.current.change?.chips.branch).toBe('foundry/second');
    });

    it('drops the preview once the language or the retention it was made from is changed', async () => {
      const hook = setup();
      await previewed(hook);
      act(() => hook.result.current.language.setValue('en'));
      expect(hook.result.current.change).toBeNull();
    });
  });

  describe('opening the pull request', () => {
    it('opens what was previewed onto the repository and base branch picked when the person clicks, then shows its link', async () => {
      const openSpaceSettings = vi.fn(async () => opened());
      const hook = setup({ openSpaceSettings });
      await previewed(hook);
      act(() => hook.result.current.change?.pullRequest.target?.choose('azure-devops:contoso/Payments/order-api'));
      act(() => hook.result.current.change?.pullRequest.target?.setBase('develop'));
      expect(hook.result.current.change?.chips).toMatchObject({ target: 'contoso/Payments/order-api', base: 'develop' });
      expect(hook.result.current.change?.pullRequest.target?.openText).toBe('Open PR on Azure DevOps');
      act(() => hook.result.current.change?.pullRequest.target?.open());
      await waitFor(() => expect(hook.result.current.change?.pullRequest.opened).toEqual({ address: opened().address }));
      expect(openSpaceSettings).toHaveBeenCalledWith({ retentionDays: '14' }, { forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'develop' });
      expect(hook.result.current.change?.pullRequest.target?.disabled).toBe(true);
    });

    it('opens one pull request only when the button is clicked twice before the answer', async () => {
      const answer = deferred<OpenedPullRequest>();
      const openSpaceSettings = vi.fn(() => answer.promise);
      const hook = setup({ openSpaceSettings });
      await previewed(hook);
      act(() => hook.result.current.change?.pullRequest.target?.open());
      act(() => hook.result.current.change?.pullRequest.target?.open());
      expect(openSpaceSettings).toHaveBeenCalledTimes(1);
      await act(async () => answer.resolve(opened()));
      act(() => hook.result.current.change?.pullRequest.target?.open());
      expect(openSpaceSettings).toHaveBeenCalledTimes(1);
    });

    it('shows the refusal next to the button and in the shell, and lets the person try again', async () => {
      const openSpaceSettings = vi.fn()
        .mockRejectedValueOnce(new FoundryRefusal('Repository not allowed', 'NotYours', ['acme']))
        .mockResolvedValueOnce(opened());
      const hook = setup({ openSpaceSettings });
      await previewed(hook);
      act(() => hook.result.current.change?.pullRequest.target?.open());
      await waitFor(() => expect(hook.result.current.change?.pullRequest.refused).toBe('Not yours: acme'));
      expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotYours' }));
      expect(hook.result.current.change?.pullRequest.target?.disabled).toBe(false);
      act(() => hook.result.current.change?.pullRequest.target?.open());
      await waitFor(() => expect(hook.result.current.change?.pullRequest.opened).not.toBeNull());
      expect(hook.result.current.change?.pullRequest.refused).toBeNull();
    });

    it('shows the address of a pull request opened while the person tried to edit: Save, language and retention are disabled meanwhile', async () => {
      const answer = deferred<OpenedPullRequest>();
      const hook = setup({ openSpaceSettings: () => answer.promise });
      await previewed(hook);
      act(() => hook.result.current.change?.pullRequest.target?.open());
      expect(hook.result.current.save.disabled).toBe(true);
      expect(hook.result.current.language.disabled).toBe(true);
      expect(hook.result.current.retention.disabled).toBe(true);
      const typed = hook.result.current.retention.value;
      act(() => hook.result.current.retention.setValue('15'));
      expect(hook.result.current.retention.value).toBe(typed);
      await act(async () => answer.resolve(opened()));
      expect(hook.result.current.change?.pullRequest.opened).not.toBeNull();
      expect(hook.result.current.save.disabled).toBe(false);
    });

    it('offers no opening, and says so, when the team space allows no repository', async () => {
      const hook = setup({ teamFolder: async () => folder({ repositories: [] }) });
      await previewed(hook);
      expect(hook.result.current.change?.pullRequest.target).toBeNull();
      expect(hook.result.current.change?.chips.target).toBeNull();
    });

    it('falls back on the first repository when the one picked is no longer allowed', async () => {
      const hook = setup();
      await previewed(hook);
      act(() => hook.result.current.change?.pullRequest.target?.choose('github:gone/repository'));
      expect(hook.result.current.change?.pullRequest.target?.value).toBe('github:acme/payments');
    });
  });

  it('ignores every answer that comes after the screen was left, and starts again without what it read for a new API', async () => {
    const late = deferred<SpaceSettings>();
    const hook = setup({ spaceSettings: () => late.promise });
    await waitFor(() => expect(hook.result.current.divergences).not.toBeNull());
    hook.unmount();
    await act(async () => late.resolve(settings()));
    expect(hook.onRefusal).not.toHaveBeenCalled();

    const again = setup();
    await ready(again);
    const other = fakeFoundryApi({
      divergenceFollowUps: async () => followUps(), teamFolder: async () => folder(), microcksConnection: async () => connection(),
      spaceSettings: () => new Promise<SpaceSettings>(() => {})
    });
    again.rerender({ api: other });
    expect(again.result.current.save.disabled).toBe(true);
    expect(again.result.current.retention.value).toBe('7');
    expect(again.result.current.change).toBeNull();
  });

  it('never shows what it read for the previous API with a new one, not even for one render', async () => {
    const api = fakeFoundryApi({
      divergenceFollowUps: async () => followUps(), teamFolder: async () => folder(), microcksConnection: async () => connection(),
      spaceSettings: async () => settings({ retentionDays: '30' })
    });
    const other = fakeFoundryApi({ spaceSettings: () => new Promise<SpaceSettings>(() => {}) });
    const committed: { api: SettingsGateway; retention: string }[] = [];
    const hook = renderHook((props: Partial<SettingsViewModelInput>) => {
      const viewModel = useSettingsViewModel({ api, labels, onRefusal: vi.fn(), ...props });
      useLayoutEffect(() => {
        committed.push({ api: props.api ?? api, retention: viewModel.retention.value });
      });
      return viewModel;
    }, { initialProps: {} });
    await waitFor(() => expect(hook.result.current.retention.value).toBe('30'));
    hook.rerender({ api: other });
    expect(committed.filter(each => each.api === other).map(each => each.retention)).toEqual(['7']);
  });

  it('drops the settings of the previous API read between the render of a new API and its effects', async () => {
    const late = deferred<SpaceSettings>();
    const old = fakeFoundryApi({ spaceSettings: () => late.promise });
    const next = fakeFoundryApi({ spaceSettings: () => new Promise<SpaceSettings>(() => {}) });
    const shown: string[] = [];
    const Probe = ({ api }: { api: SettingsGateway }) => {
      const viewModel = useSettingsViewModel({ api, labels, onRefusal: vi.fn() });
      useLayoutEffect(() => {
        if (api === next) {
          late.resolve(settings({ retentionDays: '30' }));
        }
      }, [api]);
      useLayoutEffect(() => {
        shown.push(viewModel.retention.value);
      });
      return null;
    };
    await withoutAct(async ({ render }) => {
      await render(createElement(Probe, { api: old }));
      await render(createElement(Probe, { api: next }));
    });
    expect(shown.length).toBeGreaterThan(1);
    expect(shown.filter(each => each !== '7')).toEqual([]);
  });

  it('drops a read answered after the screen moved to another API', async () => {
    const first = deferred<SpaceSettings>();
    const second = deferred<SpaceSettings>();
    const answers = [first, second];
    const api = fakeFoundryApi({ spaceSettings: () => answers.shift()!.promise, divergenceFollowUps: async () => followUps(), teamFolder: async () => folder(), microcksConnection: async () => connection() });
    const hook = renderHook((props: Partial<SettingsViewModelInput>) => useSettingsViewModel({ api, labels, onRefusal: vi.fn(), ...props }), { initialProps: {} });
    hook.rerender({ api: { ...api } });
    await act(async () => second.resolve(settings({ retentionDays: '60' })));
    await act(async () => first.resolve(settings({ retentionDays: '10' })));
    expect(hook.result.current.retention.value).toBe('60');
  });
});

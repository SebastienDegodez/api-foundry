import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import {
  FoundryRefusal,
  type DictionaryProposals,
  type OpenedPullRequest,
  type TeamFolder,
  type TeamFolderChange,
  type TeamMemory
} from '../../ports/FoundryApi';
import { aTeamFolderChange, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useContextViewModel, type ContextViewModelInput } from './useContextViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.context.oneValue': '1 value',
  'ui.context.valueCount': '{0} values',
  'ui.context.memory.times': '{0}×',
  'ui.context.memory.none': 'Nothing confirmed {0} times yet',
  'ui.context.memory.promoted': 'Promoted: {0} ({1})',
  'ui.context.memory.discarded': 'Discarded {1} of {0}',
  'ui.context.traffic.none': 'Nothing seen {0} times yet',
  'ui.context.open': 'Open PR on {0}',
  'ui.context.rules.ruleset': 'Ruleset {0}',
  'ui.context.rules.level.error': 'Error',
  'ui.context.algorithms.state.ON': 'On',
  'ui.context.algorithms.state.ALWAYS_ON': 'Always on',
  'ui.context.algorithms.aria.ON': '{0} is on',
  'ui.context.algorithms.aria.ALWAYS_ON': '{0} always runs',
  'ui.context.algorithms.ignored.UNKNOWN': '{0} is unknown',
  'ui.context.algorithms.what.boundary.values': 'Min and max',
  'ui.context.skills.company': 'Company',
  'ui.context.skills.team': 'Team',
  'ui.context.skills.commit': 'at {0}',
  'ui.context.skills.reason.SkillDescriptionMissing': 'no description',
  'ui.context.ai.used': 'Used',
  'ui.context.ai.use': 'Use',
  'ui.context.ai.none': 'No AI',
  'ui.context.thresholdInvalid': '« {0} » is not a threshold',
  'ui.audit.title.audit.naming': 'Inconsistent naming',
  'ui.refusal.NotYours': 'Not yours: {0}',
  'ui.refusal.DictionaryNotReadable': 'The dictionary cannot be read'
};

const dictionaries = [
  { name: 'order-status.csv', field: 'order.status', values: 1, text: 'PENDING' },
  { name: 'currencies.csv', field: 'payment.currency', values: 3, text: 'EUR\nUSD\nGBP' }
];
const folder = (overrides: Partial<TeamFolder> = {}): TeamFolder => ({
  dictionaries, confidenceThreshold: '0.80', confidenceThresholdValid: true,
  repositories: [{ forge: 'github', name: 'acme/payments' }, { forge: 'azure-devops', name: 'contoso/Payments/order-api' }], ...overrides
});
const learned = { field: 'customer.id', value: 'CUS-20931', confirmations: 3 };
const memory = (...proposed: TeamMemory['proposed']): TeamMemory => ({ proposed, promoted: [], threshold: 3 });
const observed = { field: 'order.status', value: 'SHIPPED', observations: 12, dictionary: 'order-status.csv' };
const traffic = (...proposed: DictionaryProposals['proposed']): DictionaryProposals => ({ proposed, threshold: 5 });
const opened = (n = 9): OpenedPullRequest => ({ address: `https://github.com/acme/payments/pull/${n}`, branch: `foundry/context-${n}` });

// A promise the test settles when it wants, to make an answer arrive late or out of order.
function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<ContextViewModelInput> = {}) {
  const onRefusal = vi.fn();
  const onAdministration = vi.fn();
  const api = fakeFoundryApi({ teamFolder: async () => folder(), ...overrides });
  const hook = renderHook((props: Partial<ContextViewModelInput>) => useContextViewModel({
    api, labels, onRefusal, onAdministration, ...input, ...props
  }), { initialProps: {} });
  return { ...hook, api, onRefusal, onAdministration };
}

const ready = (hook: ReturnType<typeof setup>) => waitFor(() => expect(hook.result.current.zones).not.toBeNull());
const editing = async (hook: ReturnType<typeof setup>, index = 0) => {
  await ready(hook);
  act(() => hook.result.current.zones?.dictionaries.rows[index]?.edit());
};

describe('useContextViewModel', () => {
  it('reads every zone and writes its rows: algorithms, rules, dictionaries, memory, traffic, skills, engines', async () => {
    const hook = setup({
      algorithms: async () => ({
        algorithms: [{ algorithm: 'boundary.values', version: 1, state: 'ON' }, { algorithm: 'contract.numbers', version: 2, state: 'ALWAYS_ON' }],
        ignored: [{ name: 'made.up', reason: 'UNKNOWN' }]
      }),
      auditRules: async () => ({ ruleset: 'acme v2', rules: [{ rule: 'security.authentication', version: 3, family: 'security', setting: 'error', category: 'API2:2023' }] }),
      teamMemory: async () => ({ proposed: [learned], promoted: [{ file: 'customer.yaml', field: 'customer.id', values: 2 }], threshold: 3 }),
      dictionaryProposals: async () => traffic(observed),
      teamSkills: async () => ({
        skills: [{ name: 'refunds', from: 'team', kind: 'agent', file: '.foundry/skills/refunds.md', description: 'Explains refunds', commit: 'a41f9c2e0d4b' },
          { name: 'tone', from: 'company', kind: 'skill', file: 'tone.md', description: 'Keeps a tone', commit: null }],
        refused: [{ from: 'team', file: 'broken.md', reason: 'SkillDescriptionMissing' }]
      }),
      aiEngines: async () => ({ engines: [{ provider: 'copilot-cli', model: 'gpt-4.1' }], chosen: 'copilot-cli' })
    });
    expect(hook.result.current.zones).toBeNull();
    await ready(hook);
    await waitFor(() => expect(hook.result.current.zones?.ai.engines).not.toBeNull());
    await waitFor(() => expect(hook.result.current.zones?.skills.list).not.toBeNull());
    await waitFor(() => expect(hook.result.current.zones?.memory.traffic).not.toBeNull());
    await waitFor(() => expect(hook.result.current.zones?.memory.learned).not.toBeNull());
    await waitFor(() => expect(hook.result.current.algorithms).not.toBeNull());
    await waitFor(() => expect(hook.result.current.rules).not.toBeNull());
    const vm = hook.result.current;
    expect(vm.algorithms?.rows.map(row => [row.key, row.className, row.description, row.version, row.checked, row.ariaLabel, row.stateClass, row.stateText])).toEqual([
      ['boundary.values 1', 'algorithm', 'Min and max', 'v1', true, 'boundary.values v1 is on', 'on', 'On'],
      ['contract.numbers 2', 'algorithm', '', 'v2', true, 'contract.numbers v2 always runs', 'always', 'Always on']]);
    expect(vm.algorithms?.warnings).toEqual([{ key: 'made.up', text: 'made.up is unknown' }]);
    expect(vm.rules).toEqual({
      ruleset: 'Ruleset acme v2',
      rows: [{ key: 'security.authentication', setting: 'error', rule: 'security.authentication', title: 'ui.audit.title.security.authentication · API2:2023', version: 'v3', mark: '✕', levelText: 'Error' }]
    });
    expect(vm.zones?.dictionaries.rows.map(row => [row.name, row.field, row.values, row.selected, row.ariaLabel])).toEqual([
      ['order-status.csv', 'order.status', '1 value', false, 'ui.context.editDictionary'],
      ['currencies.csv', 'payment.currency', '3 values', false, 'ui.context.editDictionary']]);
    expect(vm.zones?.dictionaries.editor).toBeNull();
    expect(vm.zones?.memory.learned?.rows[0]).toMatchObject({ key: 'customer.id\nCUS-20931', field: 'customer.id', value: 'CUS-20931', seen: '3×' });
    expect(vm.zones?.memory.learned?.promoted).toBe('Promoted: customer.yaml (customer.id)');
    expect(vm.zones?.memory.traffic?.rows[0]).toMatchObject({ key: 'order.status\nSHIPPED\norder-status.csv', seen: '12×', dictionary: 'order-status.csv' });
    expect(vm.zones?.skills.noAi).toBe(false);
    expect(vm.zones?.skills.list?.rows).toEqual([
      { key: 'team:.foundry/skills/refunds.md', name: 'refunds', agent: true, origin: 'Team', commit: 'at a41f9c2', commitTitle: 'a41f9c2e0d4b', description: 'Explains refunds' },
      { key: 'company:tone.md', name: 'tone', agent: false, origin: 'Company', commit: null, commitTitle: '', description: 'Keeps a tone' }]);
    expect(vm.zones?.skills.list?.refused).toEqual([{ key: 'team:broken.md', origin: 'Team', file: 'broken.md', reason: 'no description' }]);
    expect(vm.zones?.ai.engines?.rows).toEqual([
      { key: 'copilot-cli', used: true, name: 'GitHub Copilot CLI', model: 'gpt-4.1', useText: 'Used', noneHint: false },
      { key: 'none', used: false, name: 'No AI', model: null, useText: 'Use', noneHint: true }]);
    expect(vm.change).toBeNull();
  });

  it('says skills cannot act when the space uses no AI, and none of the lists while they are not read', async () => {
    const hook = setup({ aiEngines: async () => ({ engines: [{ provider: 'copilot-cli', model: 'gpt-4.1' }], chosen: null }) });
    await waitFor(() => expect(hook.result.current.zones?.skills.noAi).toBe(true));
    expect(hook.result.current.zones?.memory.learned?.none).toBe('Nothing confirmed 3 times yet');
  });

  it('shows the header and the zones that were read, and the refusal, when the team folder cannot be read', async () => {
    const hook = setup({
      teamFolder: async () => { throw new FoundryRefusal('Not yours', 'NotYours', ['acme']); },
      algorithms: async () => ({ algorithms: [], ignored: [] })
    });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Not yours', reason: 'NotYours', parameters: ['acme'] }));
    await waitFor(() => expect(hook.result.current.algorithms).not.toBeNull());
    expect(hook.result.current.zones).toBeNull();
  });

  it('shows the refusal of any other zone through the shell, and clears it once the folder is read', async () => {
    const hook = setup({ teamSkills: async () => { throw new Error('skills down'); } });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'skills down' }));
    await ready(hook);
    expect(hook.onRefusal).toHaveBeenCalledWith(null);
  });

  it('starts the threshold at the one the team holds, or at 0.80 when it is not a threshold, and says so', async () => {
    const valid = setup({ teamFolder: async () => folder({ confidenceThreshold: '0.9' }) });
    await ready(valid);
    expect(valid.result.current.zones?.ai.threshold).toMatchObject({ value: '0.9', output: '0.90', invalid: null });
    const invalid = setup({ teamFolder: async () => folder({ confidenceThreshold: 'high', confidenceThresholdValid: false }) });
    await ready(invalid);
    expect(invalid.result.current.zones?.ai.threshold).toMatchObject({ value: '0.80', output: '0.80', invalid: '« high » is not a threshold' });
  });

  describe('a dictionary', () => {
    it('opens its editor on its text, selects its row, and closes it again', async () => {
      const hook = setup();
      await editing(hook, 1);
      expect(hook.result.current.zones?.dictionaries.rows.map(row => [row.selected, row.pressed])).toEqual([[false, false], [true, true]]);
      expect(hook.result.current.zones?.dictionaries.editor).toMatchObject({ heading: 'ui.context.content', text: 'EUR\nUSD\nGBP', refused: null, flags: [] });
      act(() => hook.result.current.zones?.dictionaries.editor?.cancel());
      expect(hook.result.current.zones?.dictionaries.editor).toBeNull();
    });

    it('previews the text typed as the pull request it would open, with its flags beside the editor and in the change', async () => {
      const previewTeamFolderChange = vi.fn(async () => aTeamFolderChange({
        addedLines: 2, removedLines: 1,
        diff: [{ kind: 'REMOVED', text: 'PENDING' }, { kind: 'ADDED', text: 'SHIPPED' }, { kind: 'UNCHANGED', text: 'password' }],
        flags: [{ reason: 'SecretSuspected', path: 'order-status.csv', detail: 'password', message: 'Looks like a credential (password).' }]
      }));
      const hook = setup({ previewTeamFolderChange });
      await editing(hook);
      act(() => hook.result.current.zones?.dictionaries.editor?.setText('PENDING\nSHIPPED'));
      act(() => hook.result.current.zones?.dictionaries.editor?.preview());
      await waitFor(() => expect(hook.result.current.change).not.toBeNull());
      expect(previewTeamFolderChange).toHaveBeenCalledWith({ kind: 'dictionary', name: 'order-status.csv', text: 'PENDING\nSHIPPED' });
      const { change, zones } = hook.result.current;
      expect(zones?.dictionaries.editor?.flags).toEqual(['Looks like a credential (password).']);
      expect(change?.chips).toEqual({ target: 'acme/payments', base: 'main', branch: 'foundry/dictionary-order-status' });
      expect(change?.file).toEqual({ path: '.foundry/dictionaries/order-status.csv', added: '+2', removed: '−1' });
      expect(change?.diff.lines).toEqual([
        { key: '0', kind: 'removed', text: '- PENDING' }, { key: '1', kind: 'added', text: '+ SHIPPED' }, { key: '2', kind: 'unchanged', text: '  password' }]);
      expect(change?.pullRequest).toMatchObject({ title: 'foundry: update dictionary order-status.csv', body: 'Adds SHIPPED.', bodyRows: 6, flags: ['Looks like a credential (password).'] });
      expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
    });

    it('shows the refusal next to the editor and in the shell, written again in another language', async () => {
      const hook = setup({ previewTeamFolderChange: async () => { throw new FoundryRefusal('Cannot read it', 'DictionaryNotReadable', []); } });
      await editing(hook);
      act(() => hook.result.current.zones?.dictionaries.editor?.preview());
      await waitFor(() => expect(hook.result.current.zones?.dictionaries.editor?.refused).toBe('The dictionary cannot be read'));
      expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'Cannot read it', reason: 'DictionaryNotReadable', parameters: [] });
      hook.rerender({ labels: { ...labels, 'ui.refusal.DictionaryNotReadable': 'Le dictionnaire est illisible' } });
      expect(hook.result.current.zones?.dictionaries.editor?.refused).toBe('Le dictionnaire est illisible');
      expect(hook.result.current.change).toBeNull();
    });

    it('drops a preview that answers after the editor was cancelled, or another dictionary opened', async () => {
      const first = deferred<TeamFolderChange>();
      const hook = setup({ previewTeamFolderChange: vi.fn(() => first.promise) });
      await editing(hook);
      act(() => hook.result.current.zones?.dictionaries.editor?.preview());
      act(() => hook.result.current.zones?.dictionaries.editor?.cancel());
      await act(async () => first.resolve(aTeamFolderChange()));
      expect(hook.result.current.change).toBeNull();

      const second = deferred<TeamFolderChange>();
      const other = setup({ previewTeamFolderChange: vi.fn(() => second.promise) });
      await editing(other, 0);
      act(() => other.result.current.zones?.dictionaries.editor?.preview());
      act(() => other.result.current.zones?.dictionaries.rows[1]?.edit());
      await act(async () => second.resolve(aTeamFolderChange()));
      expect(other.result.current.change).toBeNull();
      expect(other.result.current.zones?.dictionaries.editor?.text).toBe('EUR\nUSD\nGBP');
    });

    it('drops a preview still loading when the text is typed', async () => {
      const first = deferred<TeamFolderChange>();
      const hook = setup({ previewTeamFolderChange: vi.fn(() => first.promise) });
      await editing(hook);
      act(() => hook.result.current.zones?.dictionaries.editor?.preview());
      act(() => hook.result.current.zones?.dictionaries.editor?.setText('PENDING\nSHIPPED'));
      await act(async () => first.resolve(aTeamFolderChange()));
      expect(hook.result.current.change).toBeNull();
    });

    it('shows the preview asked for last when two answer out of order, and drops a refusal that comes late', async () => {
      const first = deferred<TeamFolderChange>();
      const second = deferred<TeamFolderChange>();
      const previewTeamFolderChange = vi.fn().mockReturnValueOnce(first.promise).mockReturnValueOnce(second.promise);
      const hook = setup({ previewTeamFolderChange });
      await editing(hook);
      act(() => hook.result.current.zones?.dictionaries.editor?.preview());
      act(() => hook.result.current.zones?.dictionaries.editor?.preview());
      await act(async () => second.resolve(aTeamFolderChange({ title: 'second' })));
      await act(async () => first.reject(new FoundryRefusal('late', 'NotYours', ['x'])));
      expect(hook.result.current.change?.pullRequest.title).toBe('second');
      expect(hook.result.current.zones?.dictionaries.editor?.refused).toBeNull();
      expect(hook.onRefusal).not.toHaveBeenCalledWith(expect.objectContaining({ message: 'late' }));
    });

    it('drops the preview once the text it was made from is typed over', async () => {
      const hook = setup();
      await editing(hook);
      act(() => hook.result.current.zones?.dictionaries.editor?.preview());
      await waitFor(() => expect(hook.result.current.change).not.toBeNull());
      act(() => hook.result.current.zones?.dictionaries.editor?.setText('PENDING\nSHIPPED\nDONE'));
      expect(hook.result.current.change).toBeNull();
      expect(hook.result.current.zones?.dictionaries.editor?.text).toBe('PENDING\nSHIPPED\nDONE');
    });

    it('keeps the flags of a change out of the editor unless it was made from the editor', async () => {
      const hook = setup({
        teamMemory: async () => memory(learned),
        previewTeamFolderChange: async () => aTeamFolderChange({ flags: [{ reason: 'SecretSuspected', path: 'p', detail: 'd', message: 'Looks like a credential.' }] })
      });
      await editing(hook);
      await waitFor(() => expect(hook.result.current.zones?.memory.learned?.rows).toHaveLength(1));
      act(() => hook.result.current.zones?.memory.learned?.rows[0]?.promote());
      await waitFor(() => expect(hook.result.current.change?.pullRequest.flags).toEqual(['Looks like a credential.']));
      expect(hook.result.current.zones?.dictionaries.editor?.flags).toEqual([]);
    });
  });

  describe('the pull request of a change', () => {
    const previewed = async (overrides: Parameters<typeof fakeFoundryApi>[0] = {}) => {
      const hook = setup(overrides);
      await editing(hook);
      act(() => hook.result.current.zones?.dictionaries.editor?.setText('PENDING\nSHIPPED'));
      act(() => hook.result.current.zones?.dictionaries.editor?.preview());
      await waitFor(() => expect(hook.result.current.change).not.toBeNull());
      return hook;
    };

    it('opens what was previewed onto the repository and base branch picked when the person clicks, then shows its link', async () => {
      const openTeamFolderChange = vi.fn(async () => opened());
      const hook = await previewed({ openTeamFolderChange });
      expect(hook.result.current.change?.pullRequest.target).toMatchObject({ value: 'github:acme/payments', openText: 'Open PR on GitHub', disabled: false });
      act(() => hook.result.current.change?.pullRequest.target?.choose('azure-devops:contoso/Payments/order-api'));
      act(() => hook.result.current.change?.pullRequest.target?.setBase('develop'));
      expect(hook.result.current.change?.pullRequest.target?.openText).toBe('Open PR on Azure DevOps');
      expect(hook.result.current.change?.chips).toMatchObject({ target: 'contoso/Payments/order-api', base: 'develop' });
      act(() => hook.result.current.change?.pullRequest.target?.open());
      await waitFor(() => expect(hook.result.current.change?.pullRequest.opened).toEqual({ address: 'https://github.com/acme/payments/pull/9' }));
      expect(openTeamFolderChange).toHaveBeenCalledWith(
        { kind: 'dictionary', name: 'order-status.csv', text: 'PENDING\nSHIPPED' },
        { forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'develop' });
      expect(hook.result.current.change?.pullRequest.target?.disabled).toBe(true);
      act(() => hook.result.current.change?.pullRequest.target?.open());
      expect(openTeamFolderChange).toHaveBeenCalledTimes(1);
    });

    it('opens one pull request only when the button is clicked twice before the answer', async () => {
      const answer = deferred<OpenedPullRequest>();
      const openTeamFolderChange = vi.fn(() => answer.promise);
      const hook = await previewed({ openTeamFolderChange });
      act(() => hook.result.current.change?.pullRequest.target?.open());
      act(() => hook.result.current.change?.pullRequest.target?.open());
      expect(openTeamFolderChange).toHaveBeenCalledTimes(1);
      expect(hook.result.current.change?.pullRequest.target?.disabled).toBe(true);
      await act(async () => answer.resolve(opened()));
      expect(hook.result.current.change?.pullRequest.opened?.address).toBe('https://github.com/acme/payments/pull/9');
    });

    it('shows the refusal next to the button and in the shell, and lets the person try again', async () => {
      const openTeamFolderChange = vi.fn().mockRejectedValueOnce(new FoundryRefusal('Not yours', 'NotYours', ['acme/payments'])).mockResolvedValueOnce(opened());
      const hook = await previewed({ openTeamFolderChange });
      act(() => hook.result.current.change?.pullRequest.target?.open());
      await waitFor(() => expect(hook.result.current.change?.pullRequest.refused).toBe('Not yours: acme/payments'));
      expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'Not yours', reason: 'NotYours', parameters: ['acme/payments'] });
      expect(hook.result.current.change?.pullRequest.target?.disabled).toBe(false);
      act(() => hook.result.current.change?.pullRequest.target?.open());
      await waitFor(() => expect(hook.result.current.change?.pullRequest.opened).not.toBeNull());
      expect(hook.result.current.change?.pullRequest.refused).toBeNull();
    });

    it('disables the editor, the slider and Preview while opening, and shows the answer of an opening whatever was tried meanwhile', async () => {
      const answer = deferred<OpenedPullRequest>();
      const hook = await previewed({ openTeamFolderChange: vi.fn(() => answer.promise) });
      act(() => hook.result.current.change?.pullRequest.target?.open());
      expect(hook.result.current.zones?.dictionaries.editor?.disabled).toBe(true);
      expect(hook.result.current.zones?.ai.threshold.disabled).toBe(true);
      act(() => hook.result.current.zones?.dictionaries.rows[1]?.edit());
      act(() => hook.result.current.zones?.dictionaries.editor?.cancel());
      expect(hook.result.current.change).not.toBeNull();
      await act(async () => answer.resolve(opened()));
      expect(hook.result.current.change?.pullRequest.opened).not.toBeNull();
      expect(hook.result.current.zones?.dictionaries.editor?.disabled).toBe(false);
      expect(hook.result.current.zones?.ai.threshold.disabled).toBe(false);
    });

    it('shows the refusal of an opening whatever was tried meanwhile', async () => {
      const answer = deferred<OpenedPullRequest>();
      const hook = await previewed({ openTeamFolderChange: vi.fn(() => answer.promise) });
      act(() => hook.result.current.change?.pullRequest.target?.open());
      act(() => hook.result.current.zones?.dictionaries.editor?.cancel());
      await act(async () => answer.reject(new FoundryRefusal('Not yours', 'NotYours', ['acme'])));
      expect(hook.onRefusal).toHaveBeenLastCalledWith(expect.objectContaining({ reason: 'NotYours' }));
      expect(hook.result.current.zones?.dictionaries.editor).not.toBeNull();
    });

    it('offers no opening, and says so, when the team space allows no repository', async () => {
      const hook = await previewed({ teamFolder: async () => folder({ repositories: [] }) });
      expect(hook.result.current.change?.pullRequest.target).toBeNull();
      expect(hook.result.current.change?.chips.target).toBeNull();
    });
  });

  describe('the confidence threshold', () => {
    it('drops a preview still loading when the slider moves', async () => {
      const first = deferred<TeamFolderChange>();
      const hook = setup({ previewTeamFolderChange: vi.fn(() => first.promise) });
      await ready(hook);
      act(() => hook.result.current.zones?.ai.threshold.preview());
      act(() => hook.result.current.zones?.ai.threshold.setValue('0.95'));
      await act(async () => first.resolve(aTeamFolderChange({ path: '.foundry/config.yaml' })));
      expect(hook.result.current.change).toBeNull();
    });

    it('previews the threshold with two decimals, and drops the preview when the slider moves', async () => {
      const previewTeamFolderChange = vi.fn(async () => aTeamFolderChange({ path: '.foundry/config.yaml' }));
      const hook = setup({ previewTeamFolderChange });
      await ready(hook);
      act(() => hook.result.current.zones?.ai.threshold.setValue('0.9'));
      expect(hook.result.current.zones?.ai.threshold.output).toBe('0.90');
      act(() => hook.result.current.zones?.ai.threshold.preview());
      await waitFor(() => expect(hook.result.current.change?.file.path).toBe('.foundry/config.yaml'));
      expect(previewTeamFolderChange).toHaveBeenCalledWith({ kind: 'threshold', threshold: '0.90' });
      act(() => hook.result.current.zones?.ai.threshold.setValue('0.95'));
      expect(hook.result.current.change).toBeNull();
    });

    it('shows the refusal next to the threshold only', async () => {
      const hook = setup({ previewTeamFolderChange: async () => { throw new FoundryRefusal('Out of range', 'NotYours', ['1.5']); } });
      await ready(hook);
      act(() => hook.result.current.zones?.ai.threshold.preview());
      await waitFor(() => expect(hook.result.current.zones?.ai.threshold.refused).toBe('Not yours: 1.5'));
      expect(hook.result.current.zones?.memory.refused).toBeNull();
      expect(hook.result.current.zones?.dictionaries.editor).toBeNull();
    });
  });

  describe('the memory and the traffic', () => {
    it('promotes a learned value and a value seen in traffic by previewing the pull request of each', async () => {
      const previewTeamFolderChange = vi.fn(async () => aTeamFolderChange({ path: '.foundry/memory/customer.yaml' }));
      const hook = setup({ teamMemory: async () => memory(learned), dictionaryProposals: async () => traffic(observed), previewTeamFolderChange });
      await waitFor(() => expect(hook.result.current.zones?.memory.learned?.rows).toHaveLength(1));
      await waitFor(() => expect(hook.result.current.zones?.memory.traffic?.rows).toHaveLength(1));
      act(() => hook.result.current.zones?.memory.learned?.rows[0]?.promote());
      await waitFor(() => expect(hook.result.current.change?.file.path).toBe('.foundry/memory/customer.yaml'));
      expect(previewTeamFolderChange).toHaveBeenLastCalledWith({ kind: 'memory', field: 'customer.id', value: 'CUS-20931' });
      act(() => hook.result.current.zones?.memory.traffic?.rows[0]?.promote());
      await waitFor(() => expect(previewTeamFolderChange).toHaveBeenCalledTimes(2));
      expect(previewTeamFolderChange).toHaveBeenLastCalledWith({ kind: 'observed', field: 'order.status', value: 'SHIPPED' });
    });

    it('discards a learned value for good, shows the list as it now reads and says what was discarded', async () => {
      const discardLearnedValue = vi.fn(async () => memory());
      const hook = setup({ teamMemory: async () => memory(learned), discardLearnedValue });
      await waitFor(() => expect(hook.result.current.zones?.memory.learned?.rows).toHaveLength(1));
      act(() => hook.result.current.zones?.memory.learned?.rows[0]?.discard());
      await waitFor(() => expect(hook.result.current.zones?.memory.note).toBe('Discarded CUS-20931 of customer.id'));
      expect(discardLearnedValue).toHaveBeenCalledWith('customer.id', 'CUS-20931');
      expect(hook.result.current.zones?.memory.learned?.rows).toEqual([]);
    });

    it('discards a value seen in traffic, and shows the refusal next to the memory', async () => {
      const discardObservedValue = vi.fn().mockRejectedValueOnce(new FoundryRefusal('Not found', 'NotYours', ['SHIPPED'])).mockResolvedValueOnce(traffic());
      const hook = setup({ dictionaryProposals: async () => traffic(observed), discardObservedValue });
      await waitFor(() => expect(hook.result.current.zones?.memory.traffic?.rows).toHaveLength(1));
      act(() => hook.result.current.zones?.memory.traffic?.rows[0]?.discard());
      await waitFor(() => expect(hook.result.current.zones?.memory.refused).toBe('Not yours: SHIPPED'));
      expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'Not found', reason: 'NotYours', parameters: ['SHIPPED'] });
      act(() => hook.result.current.zones?.memory.traffic?.rows[0]?.discard());
      await waitFor(() => expect(hook.result.current.zones?.memory.note).toBe('Discarded SHIPPED of order.status'));
      expect(hook.result.current.zones?.memory.refused).toBeNull();
      expect(discardObservedValue).toHaveBeenCalledWith('order.status', 'SHIPPED');
    });

    it('writes the note of a discard again in the language the person has now', async () => {
      const hook = setup({ teamMemory: async () => memory(learned), discardLearnedValue: async () => memory() });
      await waitFor(() => expect(hook.result.current.zones?.memory.learned?.rows).toHaveLength(1));
      act(() => hook.result.current.zones?.memory.learned?.rows[0]?.discard());
      await waitFor(() => expect(hook.result.current.zones?.memory.note).not.toBeNull());
      hook.rerender({ labels: { ...labels, 'ui.context.memory.discarded': 'Écarté : {1} ({0})' } });
      expect(hook.result.current.zones?.memory.note).toBe('Écarté : CUS-20931 (customer.id)');
    });

    it('shows the list answered by the discard, not an older reading that answers after it', async () => {
      const reading = deferred<TeamMemory>();
      const discarding = deferred<TeamMemory>();
      const hook = setup({
        teamMemory: vi.fn().mockResolvedValueOnce(memory(learned)).mockReturnValueOnce(reading.promise),
        discardLearnedValue: vi.fn(() => discarding.promise)
      });
      await waitFor(() => expect(hook.result.current.zones?.memory.learned?.rows).toHaveLength(1));
      act(() => hook.result.current.zones?.memory.learned?.rows[0]?.discard());
      await act(async () => discarding.resolve(memory()));
      expect(hook.result.current.zones?.memory.learned?.rows).toEqual([]);
      await act(async () => reading.resolve(memory(learned)));
      expect(hook.result.current.zones?.memory.learned?.rows).toEqual([]);
    });

    it('drops the answer of a first discard that comes after a second one, whatever the order', async () => {
      const other = { field: 'customer.id', value: 'CUS-77', confirmations: 4 };
      const first = deferred<TeamMemory>();
      const second = deferred<TeamMemory>();
      const discardLearnedValue = vi.fn().mockReturnValueOnce(first.promise).mockReturnValueOnce(second.promise);
      const hook = setup({ teamMemory: async () => memory(learned, other), discardLearnedValue });
      await waitFor(() => expect(hook.result.current.zones?.memory.learned?.rows).toHaveLength(2));
      act(() => hook.result.current.zones?.memory.learned?.rows[0]?.discard());
      act(() => hook.result.current.zones?.memory.learned?.rows[1]?.discard());
      await act(async () => second.resolve(memory()));
      await act(async () => first.resolve(memory(other)));
      expect(hook.result.current.zones?.memory.learned?.rows).toEqual([]);
      expect(hook.result.current.zones?.memory.note).toBe('Discarded CUS-77 of customer.id');
    });

    it('shows the refusal of the traffic reading next to the memory', async () => {
      const hook = setup({ dictionaryProposals: async () => { throw new FoundryRefusal('Down', 'NotYours', ['traffic']); } });
      await waitFor(() => expect(hook.result.current.zones?.memory.refused).toBe('Not yours: traffic'));
    });
  });

  it('follows the link to the Administration when the screen is ported, and does nothing otherwise, never changing the address', async () => {
    const hook = setup();
    await ready(hook);
    const event = { preventDefault: vi.fn() };
    expect(hook.result.current.zones?.ai.administration.href).toBe('#admin');
    hook.result.current.zones?.ai.administration.open(event);
    expect(event.preventDefault).toHaveBeenCalledTimes(1);
    expect(hook.onAdministration).toHaveBeenCalledTimes(1);

    const bare = setup({}, { onAdministration: undefined });
    await ready(bare);
    const kept = { preventDefault: vi.fn() };
    bare.result.current.zones?.ai.administration.open(kept);
    expect(kept.preventDefault).toHaveBeenCalledTimes(1);
  });

  it('ignores every answer that comes after the screen was left, and starts again without what it read for a new API', async () => {
    const late = deferred<TeamFolder>();
    const hook = setup({ teamFolder: vi.fn(() => late.promise), teamSkills: async () => { throw new Error('late'); } });
    await act(async () => Promise.resolve());
    hook.unmount();
    hook.onRefusal.mockClear();
    await act(async () => late.resolve(folder()));
    expect(hook.onRefusal).not.toHaveBeenCalled();

    const next = fakeFoundryApi({ teamFolder: async () => folder({ dictionaries: [dictionaries[1]!] }), algorithms: async () => ({ algorithms: [], ignored: [] }) });
    const again = setup();
    await editing(again);
    await waitFor(() => expect(again.result.current.algorithms).not.toBeNull());
    again.rerender({ api: next });
    await waitFor(() => expect(again.result.current.zones?.dictionaries.rows.map(row => row.name)).toEqual(['currencies.csv']));
    expect(again.result.current.zones?.dictionaries.editor).toBeNull();
  });
});

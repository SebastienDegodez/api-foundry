import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ReadOnlyReason } from '../../shared/ChangeButton/ChangeButton';
import { SettingsView } from './SettingsView';
import type { SettingsViewModel } from './useSettingsViewModel';

const noop = () => {};

type Change = NonNullable<SettingsViewModel['change']>;

const change = (overrides: Partial<Change['pullRequest']> = {}): Change => ({
  chips: { target: 'acme/payments', base: 'main', branch: 'foundry/settings' },
  file: { path: '.foundry/config.yaml', added: '+1', removed: '−1' },
  diff: { path: '.foundry/config.yaml', lines: [{ key: '0', kind: 'unchanged', text: '  retention:' }, { key: '1', kind: 'removed', text: '-   days: 30' }, { key: '2', kind: 'added', text: '+   days: 14' }] },
  pullRequest: {
    title: 'foundry: set the retention to 14 days', body: 'Updates the team folder.',
    target: {
      value: 'github:acme/payments', options: [{ value: 'github:acme/payments', text: 'acme/payments' }, { value: 'azure-devops:contoso/order-api', text: 'contoso/order-api' }],
      choose: noop, base: 'main', setBase: noop, open: noop, openText: 'Open PR on GitHub', disabled: false
    },
    refused: null, opened: null, ...overrides
  }
});

const viewModel = (overrides: Partial<SettingsViewModel> = {}): SettingsViewModel => ({
  label: key => `[${key}]`,
  intro: 'Settings of acme-payments',
  missingRight: null,
  save: { run: noop, disabled: false, unchanged: null },
  divergences: {
    modes: [
      { mode: 'alert-pr-on-demand', checked: false, name: 'On demand', hint: 'Alerts', hintId: 'mode-alert-pr-on-demand-hint' },
      { mode: 'pr-only', checked: true, name: 'Pull request only', hint: 'Proposes', hintId: 'mode-pr-only-hint' }
    ],
    overrides: [{ key: 'Order API 1.3', api: 'Order API 1.3', mode: 'Pull request only' }],
    noOverride: null,
    update: 'On demand',
    rules: [{ key: 'extra-field', rule: 'extra-field', treatment: 'ignore', treatmentText: 'Ignore' }, { key: 'value-outside-enum', rule: 'value-outside-enum', treatment: 'signal', treatmentText: 'Signal' }]
  },
  outputs: { github: true, zip: true, githubHint: 'a branch', azure: { offered: false, hint: 'not allowed' }, target: 'acme/payments' },
  language: { value: 'fr', setValue: noop, disabled: false, blankOption: false, options: [{ value: 'fr', text: 'Français' }, { value: 'en', text: 'English' }], invalid: null, refused: null },
  retention: { value: '30', setValue: noop, disabled: false, invalid: null, refused: null, hint: 'Between 1 and 90 days' },
  microcks: { status: 'reachable', statusText: 'Reachable', url: 'https://microcks.acme.test', account: 'foundry-reader', unreachable: false },
  database: { status: 'reachable', statusText: 'Reachable', mode: 'PostgreSQL', unavailable: false },
  change: null,
  ...overrides
});

afterEach(cleanup);

describe('SettingsView', () => {
  it('shows who may not change the settings why, on the action itself', () => {
    render(<SettingsView viewModel={viewModel({ missingRight: 'The right « Team context: Manage » is missing.' })} />);
    const save = screen.getByRole<HTMLButtonElement>('button', { name: '[ui.settings.save]', description: 'The right « Team context: Manage » is missing.' });
    expect(save.disabled).toBe(true);
  });

  it('leaves the action to who may change the settings, and keeps the reason of a reader of the space', () => {
    const { rerender } = render(<SettingsView viewModel={viewModel()} />);
    expect(screen.getByRole<HTMLButtonElement>('button', { name: '[ui.settings.save]' }).disabled).toBe(false);
    rerender(<ReadOnlyReason value="reader-notice"><SettingsView viewModel={viewModel({ missingRight: 'The right is missing.' })} /></ReadOnlyReason>);
    const save = screen.getByRole<HTMLButtonElement>('button', { name: '[ui.settings.save]' });
    expect([save.disabled, save.getAttribute('aria-describedby')]).toEqual([true, 'reader-notice']);
    expect(screen.queryByText('The right is missing.')).toBeNull();
  });

  it('writes the header and the six zones with their ids and classes', () => {
    const { container } = render(<SettingsView viewModel={viewModel()} />);
    expect(container.querySelector('section#settings.settings')?.getAttribute('aria-labelledby')).toBe('settings-title');
    expect(container.querySelector('h2#settings-title')?.textContent).toBe('[ui.settings.heading]');
    expect(container.querySelector('.heading p')?.textContent).toBe('Settings of acme-payments');
    expect(container.querySelector('.save button.primary')?.textContent).toBe('[ui.settings.save]');
    expect([...container.querySelectorAll('.zones > section')].map(zone => zone.id)).toEqual(['divergence-handling', 'outputs', 'space-language', 'retention', 'microcks', 'database']);
    expect(container.querySelector('#space-language')?.classList.contains('wide')).toBe(true);
    expect(container.querySelector('.change')).toBeNull();
  });

  it('writes the modes as disabled radios, the overrides and the rules of the divergence handling', () => {
    const { container } = render(<SettingsView viewModel={viewModel()} />);
    const radios = [...container.querySelectorAll<HTMLInputElement>('#divergence-handling fieldset input[type="radio"][name="divergence-mode"]')];
    expect(radios.map(radio => [radio.value, radio.checked, radio.disabled, radio.getAttribute('aria-describedby')])).toEqual([
      ['alert-pr-on-demand', false, true, 'mode-alert-pr-on-demand-hint'], ['pr-only', true, true, 'mode-pr-only-hint']]);
    expect(container.querySelector('#mode-pr-only-hint.hint')?.textContent).toBe('Proposes');
    expect(container.querySelector('#divergence-overrides tbody .api-chip .api')?.textContent).toBe('Order API 1.3');
    expect(container.querySelector('#divergence-update')?.textContent).toBe('[ui.settings.update] On demand');
    expect([...container.querySelectorAll('#divergence-rules tbody tr')].map(row => [row.className, row.textContent])).toEqual([
      ['ignore', 'extra-fieldIgnore'], ['signal', 'value-outside-enumSignal']]);
    expect(container.querySelector('#divergence-handling > .read-only')?.textContent).toBe('[ui.settings.readOnly]');
  });

  it('writes one row saying no API overrides the mode, and nothing of the zone before it is read', () => {
    const base = viewModel().divergences!;
    const none = render(<SettingsView viewModel={viewModel({ divergences: { ...base, overrides: [], noOverride: 'No override' } })} />);
    expect(none.container.querySelector('#divergence-overrides td.muted')?.getAttribute('colspan')).toBe('2');
    cleanup();
    const unread = render(<SettingsView viewModel={viewModel({ divergences: null })} />);
    expect(unread.container.querySelector('#divergence-overrides')).toBeNull();
    expect(unread.container.querySelector('#divergence-handling .read-only')).not.toBeNull();
  });

  it('writes the outputs as disabled boxes, the Azure DevOps one off when no repository is allowed there', () => {
    const { container } = render(<SettingsView viewModel={viewModel()} />);
    const boxes = [...container.querySelectorAll<HTMLInputElement>('#outputs input[type="checkbox"]')];
    expect(boxes.map(box => [box.checked, box.disabled])).toEqual([[true, true], [true, true], [false, true]]);
    expect(container.querySelector('#outputs label.option.off #output-azure-hint')?.textContent).toBe('not allowed');
    expect((container.querySelector('#output-target') as HTMLInputElement).value).toBe('acme/payments');
    expect(container.querySelector<HTMLInputElement>('#output-target')?.readOnly).toBe(true);
  });

  it('writes the language and the retention, each answering to the person', () => {
    const setLanguage = vi.fn();
    const setRetention = vi.fn();
    const { container } = render(<SettingsView viewModel={viewModel({
      language: { ...viewModel().language, setValue: setLanguage },
      retention: { ...viewModel().retention, setValue: setRetention }
    })} />);
    fireEvent.change(container.querySelector('#space-language-choice') as HTMLElement, { target: { value: 'en' } });
    fireEvent.change(container.querySelector('#retention-days') as HTMLElement, { target: { value: '14' } });
    expect(setLanguage).toHaveBeenCalledWith('en');
    expect(setRetention).toHaveBeenCalledWith('14');
    expect(container.querySelector('#retention-hint')?.textContent).toBe('Between 1 and 90 days');
    expect(container.querySelector('#retention-days')?.getAttribute('aria-describedby')).toBe('retention-unit retention-hint');
    expect(container.querySelector('#space-language .refused')).toBeNull();
  });

  it('writes a language that is not one with its blank option, and each refusal under its field', () => {
    const { container } = render(<SettingsView viewModel={viewModel({
      language: { ...viewModel().language, value: '', blankOption: true, invalid: '« de » is not a language', refused: 'Unsupported' },
      retention: { ...viewModel().retention, invalid: '« 400 » is out of range', refused: 'Out of range' }
    })} />);
    expect([...container.querySelectorAll<HTMLOptionElement>('#space-language-choice option')].map(option => option.value)).toEqual(['', 'fr', 'en']);
    expect([...container.querySelectorAll('#space-language p.refused[role="alert"]')].map(p => p.textContent)).toEqual(['« de » is not a language', 'Unsupported']);
    expect([...container.querySelectorAll('#retention p.refused[role="alert"]')].map(p => p.textContent)).toEqual(['« 400 » is out of range', 'Out of range']);
  });

  it('says the database is unavailable in its status, and that Foundry stays alive (#618 AC-04)', () => {
    const { container } = render(<SettingsView viewModel={viewModel({ database: { status: 'unavailable', statusText: 'Database unavailable', mode: 'PostgreSQL', unavailable: true } })} />);
    expect(container.querySelector('#database-status.status.unavailable[role="status"]')?.textContent).toBe('Database unavailable');
    expect(container.querySelector<HTMLInputElement>('#database-mode')?.value).toBe('PostgreSQL');
    expect(container.querySelector('#database p.warning')?.textContent).toBe('[ui.settings.database.unavailableHint]');
  });

  it('writes the status of Microcks in its class, and warns when it does not answer', () => {
    const { container } = render(<SettingsView viewModel={viewModel({ microcks: { status: 'unreachable', statusText: 'Unreachable', url: '', account: 'foundry-reader', unreachable: true } })} />);
    expect(container.querySelector('#microcks-status.status.unreachable[role="status"]')?.textContent).toBe('Unreachable');
    expect(container.querySelector<HTMLInputElement>('#microcks-url')?.placeholder).toBe('[ui.settings.microcks.none]');
    expect(container.querySelector<HTMLInputElement>('#microcks-account')?.value).toBe('foundry-reader');
    expect(container.querySelector('#microcks p.warning')?.textContent).toBe('[ui.settings.microcks.unreachableHint]');
  });

  it('runs Save, disables it before the settings are read, and says nothing changed', () => {
    const run = vi.fn();
    const { container } = render(<SettingsView viewModel={viewModel({ save: { run, disabled: false, unchanged: 'Nothing changed' } })} />);
    fireEvent.click(container.querySelector('.save button') as HTMLElement);
    expect(run).toHaveBeenCalledTimes(1);
    expect(container.querySelector('.save p.hint[role="status"]')?.textContent).toBe('Nothing changed');
    cleanup();
    const early = render(<SettingsView viewModel={viewModel({ save: { run, disabled: true, unchanged: null } })} />);
    expect(early.container.querySelector<HTMLButtonElement>('.save button')?.disabled).toBe(true);
    expect(early.container.querySelector('.save .hint')).toBeNull();
  });

  it('writes the pull request the change would open: chips, file, diff, title and description', () => {
    const { container } = render(<SettingsView viewModel={viewModel({ change: change() })} />);
    expect([...container.querySelectorAll('.change .chips .chip code')].map(code => code.textContent)).toEqual(['acme/payments', 'main', 'foundry/settings']);
    expect(container.querySelector('.change .file code')?.textContent).toBe('.foundry/config.yaml');
    expect(container.querySelector('.change .added-count')?.textContent).toBe('+1');
    expect(container.querySelector('.change .removed-count')?.textContent).toBe('−1');
    expect([...container.querySelectorAll('#settings-diff div')].map(line => [line.className, line.textContent])).toEqual([
      ['unchanged', '  retention:'], ['removed', '-   days: 30'], ['added', '+   days: 14']]);
    expect((container.querySelector('#settings-change-title') as HTMLInputElement).value).toBe('foundry: set the retention to 14 days');
    expect((container.querySelector('#settings-body') as HTMLTextAreaElement).readOnly).toBe(true);
  });

  it('opens the pull request onto the repository and base branch the person types, and shows its link', () => {
    const choose = vi.fn();
    const setBase = vi.fn();
    const open = vi.fn();
    const base = change().pullRequest.target!;
    const { container, rerender } = render(<SettingsView viewModel={viewModel({ change: change({ target: { ...base, choose, setBase, open } }) })} />);
    fireEvent.change(container.querySelector('#settings-target') as HTMLElement, { target: { value: 'azure-devops:contoso/order-api' } });
    fireEvent.change(container.querySelector('#settings-base') as HTMLElement, { target: { value: 'develop' } });
    fireEvent.click(container.querySelector('.target button') as HTMLElement);
    expect(choose).toHaveBeenCalledWith('azure-devops:contoso/order-api');
    expect(setBase).toHaveBeenCalledWith('develop');
    expect(open).toHaveBeenCalledTimes(1);
    expect(container.querySelector('.target button')?.textContent).toBe('Open PR on GitHub');
    rerender(<SettingsView viewModel={viewModel({ change: change({ target: { ...base, disabled: true }, opened: { address: 'https://github.com/acme/payments/pull/11' }, refused: 'Refused' }) })} />);
    expect(container.querySelector<HTMLButtonElement>('.target button')?.disabled).toBe(true);
    expect(container.querySelector('.pull-request p.refused[role="alert"]')?.textContent).toBe('Refused');
    const link = container.querySelector('p.opened[role="status"] a') as HTMLAnchorElement;
    expect([link.href, link.target, link.rel]).toEqual(['https://github.com/acme/payments/pull/11', '_blank', 'noopener']);
  });

  it('says no repository is allowed instead of the opening', () => {
    const { container } = render(<SettingsView viewModel={viewModel({ change: change({ target: null }) })} />);
    expect(container.querySelector('.target')).toBeNull();
    expect(container.querySelector('.pull-request p.hint')?.textContent).toBe('[ui.context.noRepository]');
  });
});

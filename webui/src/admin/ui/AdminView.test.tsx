import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AdminView } from './AdminView';
import type { AdminViewModel } from './useAdminViewModel';

const viewModel = (overrides: Partial<AdminViewModel> = {}): AdminViewModel => ({
  label: key => `[${key}]`,
  back: { text: 'Back to acme-payments', open: () => {} },
  providers: [
    { key: '0 copilot-cli', configured: false, name: 'GitHub Copilot CLI', model: null, endpoint: '', credential: '', how: 'Set the token', enabledFor: '—' },
    { key: '1 openai', configured: true, name: 'OpenAI', model: 'gpt-4o-mini', endpoint: 'https://api.openai.com/v1', credential: 'Key from file /k', how: '', enabledFor: 'acme-payments' }],
  usage: { callsHeading: 'Calls over 30 days', rows: [{ key: '0 openai', name: 'OpenAI', calls: 12 }], empty: null, unlisted: false, unreadable: null },
  calls: { empty: null, rows: [
    { key: '0', teamSpace: 'acme-payments', when: '12/4/26, 9:00 AM', name: 'OpenAI', model: 'gpt-4o-mini', skill: 'examples', score: '0.92', input: 'POST /payments' },
    { key: '1', teamSpace: 'acme-payments', when: '12/4/26, 9:00 AM', name: 'OpenAI', model: 'gpt-4o-mini', skill: 'examples', score: '0.92', input: 'POST /payments' }] },
  sdk: null,
  ...overrides
});

afterEach(cleanup);

describe('AdminView', () => {
  it('writes the crumbs, the header and the link back with their ids and classes', () => {
    const open = vi.fn();
    const { container } = render(<AdminView viewModel={viewModel({ back: { text: 'Back to acme-payments', open } })} />);
    expect(container.querySelector('section#administration.administration')).not.toBeNull();
    expect(container.querySelector('.crumbs')?.textContent).toBe('[ui.admin.crumbs] · Back to acme-payments');
    fireEvent.click(container.querySelector('.crumbs a') as HTMLElement);
    expect(open).toHaveBeenCalledTimes(1);
    expect(container.querySelector('h2#admin-heading')?.textContent).toBe('[ui.admin.title]');
    expect(container.querySelector('.zone-header')?.getAttribute('aria-labelledby')).toBe('admin-heading');
  });

  it('writes no link back without a team space', () => {
    const { container } = render(<AdminView viewModel={viewModel({ back: null })} />);
    expect(container.querySelector('.crumbs a')).toBeNull();
    expect(container.querySelector('.crumbs')?.textContent).toBe('[ui.admin.crumbs]');
  });

  it('writes the providers: the enabled one with its model, endpoint and secret source, the other not configured', () => {
    const { container } = render(<AdminView viewModel={viewModel()} />);
    const rows = [...container.querySelectorAll('#ai-providers tbody tr')];
    expect(rows.map(row => row.className)).toEqual(['', 'configured']);
    expect(rows[0]?.textContent).toBe('GitHub Copilot CLISet the token[ui.admin.providers.notConfigured]—');
    expect(rows[1]?.querySelector('code.model')?.textContent).toBe('gpt-4o-mini');
    expect(rows[1]?.querySelector('code.endpoint')?.textContent).toBe('https://api.openai.com/v1');
    expect(rows[1]?.querySelector('.secret')?.textContent).toBe('Key from file /k');
    expect(rows[1]?.querySelector('.status.enabled')?.textContent).toBe('✓ [ui.admin.providers.enabled]');
    expect(container.querySelector('.card[aria-label="[ui.admin.providers]"] > .hint')?.textContent).toBe('[ui.admin.providers.settings]');
  });

  it('writes the three data rules disabled, the first two checked', () => {
    const { container } = render(<AdminView viewModel={viewModel()} />);
    const rules = [...container.querySelectorAll<HTMLInputElement>('.rules input')];
    expect(rules.map(rule => [rule.checked, rule.disabled])).toEqual([[true, true], [true, true], [false, true]]);
    expect(container.querySelector('.rules .hint')?.textContent).toBe('[ui.admin.rules.hint]');
  });

  it('writes the usage and both of two identical calls', () => {
    const { container } = render(<AdminView viewModel={viewModel()} />);
    expect(container.querySelector('#ai-usage thead th:last-child')?.textContent).toBe('Calls over 30 days');
    expect(container.querySelector('#ai-usage .count')?.textContent).toBe('12');
    expect(container.querySelectorAll('#ai-calls tbody tr')).toHaveLength(2);
    expect(container.querySelector('#ai-calls tbody tr .when')?.textContent).toBe('12/4/26, 9:00 AM');
    expect(container.querySelector('#ai-calls pre.input')?.textContent).toBe('POST /payments');
    expect(container.querySelector('#ai-calls td code')?.textContent).toBe('gpt-4o-mini');
  });

  it('writes the empty states and the notices of the usage', () => {
    const { container } = render(<AdminView viewModel={viewModel({
      usage: { callsHeading: 'Calls', rows: [], empty: 'No call', unlisted: true, unreadable: 'Not read: a-team' }, calls: { empty: 'No call', rows: [] }
    })} />);
    expect(container.querySelector('#ai-usage td.empty')?.textContent).toBe('No call');
    expect([...container.querySelectorAll('.hint.unreadable')].map(note => [note.getAttribute('role'), note.textContent]))
      .toEqual([['status', '[ui.admin.usage.unlisted]'], ['status', 'Not read: a-team']]);
    expect(container.querySelector('#ai-calls td.empty')?.getAttribute('colspan')).toBe('6');
  });

  it('writes only the static zones until Foundry answers', () => {
    const { container } = render(<AdminView viewModel={viewModel({ providers: null, usage: null, calls: null })} />);
    expect(container.querySelector('#ai-providers')).toBeNull();
    expect(container.querySelector('#ai-usage')).toBeNull();
    expect(container.querySelector('#ai-calls')).toBeNull();
    expect(container.querySelector('.rules')).not.toBeNull();
    expect(container.querySelector('h3#usage-heading')?.textContent).toBe('[ui.admin.usage]');
  });

  const sdk = (overrides: Partial<NonNullable<AdminViewModel['sdk']>> = {}): NonNullable<AdminViewModel['sdk']> => ({
    rows: [{ key: 'github payments-team/acme-payments-sdk-dotnet', api: 'acme-payments', language: '.NET', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'à initialiser' }],
    empty: null, apis: ['acme-orders', 'acme-payments'], api: 'acme-payments', repository: 'payments-team/acme-payments-sdk-java', giving: false, refusal: null,
    forges: [{ value: 'github', name: 'GitHub' }, { value: 'azure-devops', name: 'Azure DevOps' }], forge: 'github', example: 'payments-team/x', chooseForge: vi.fn(),
    languages: [{ value: 'csharp', name: '.NET' }, { value: 'python', name: 'Python' }], language: 'csharp', field: 'Dépôt SDK .NET', noLanguage: null, chooseLanguage: vi.fn(),
    chooseApi: vi.fn(), typeRepository: vi.fn(), give: vi.fn(event => event.preventDefault()), ...overrides
  });

  it('offers no SDK repository setting until Foundry lets the person read them (EP-007 AC-04)', () => {
    render(<AdminView viewModel={viewModel()} />);
    expect(screen.queryByRole('region', { name: '[ui.admin.sdk.title]' })).toBeNull();
    expect(screen.queryByLabelText('Dépôt SDK .NET')).toBeNull();
  });

  it('lists the SDK repositories given and gives one for the API chosen (EP-007 AC-01)', () => {
    const zone = sdk();
    render(<AdminView viewModel={viewModel({ sdk: zone })} />);
    const region = screen.getByRole('region', { name: '[ui.admin.sdk.title]' });
    expect(within(region).getAllByRole('row').slice(1).map(row => row.textContent)).toEqual(['acme-payments.NETpayments-team/acme-payments-sdk-dotnetà initialiser']);
    fireEvent.change(within(region).getByRole('combobox', { name: '[ui.admin.sdk.api]' }), { target: { value: 'acme-orders' } });
    expect(zone.chooseApi).toHaveBeenCalledWith('acme-orders');
    fireEvent.change(within(region).getByRole('combobox', { name: '[ui.setup.contracts.forge]' }), { target: { value: 'azure-devops' } });
    expect(zone.chooseForge).toHaveBeenCalledWith('azure-devops');
    fireEvent.change(within(region).getByRole('combobox', { name: '[ui.admin.sdk.language]' }), { target: { value: 'python' } });
    expect(zone.chooseLanguage).toHaveBeenCalledWith('python');
    fireEvent.change(within(region).getByRole('textbox', { name: 'Dépôt SDK .NET' }), { target: { value: 'payments-team/x' } });
    expect(zone.typeRepository).toHaveBeenCalledWith('payments-team/x');
    fireEvent.click(within(region).getByRole('button', { name: '[ui.admin.sdk.give]' }));
    expect(zone.give).toHaveBeenCalledTimes(1);
    expect(within(region).queryByRole('alert')).toBeNull();
  });

  it('gives none, and says why, on an instance that offers no language of an SDK repository (AC-05)', () => {
    render(<AdminView viewModel={viewModel({ sdk: sdk({ languages: [], noLanguage: 'Aucun langage' }) })} />);
    const region = screen.getByRole('region', { name: '[ui.admin.sdk.title]' });
    expect(within(region).getByText('Aucun langage')).toBeTruthy();
    expect(within(region).getByRole('table')).toBeTruthy();
    expect(within(region).queryByRole('button', { name: '[ui.admin.sdk.give]' })).toBeNull();
  });

  it('writes the refusal of a gift, says when none is given, and gives nothing without a repository or while giving', () => {
    const { rerender } = render(<AdminView viewModel={viewModel({ sdk: sdk({ empty: '[none]', rows: [], refusal: 'Droit manquant pour l\'application Foundry : workflows: write' }) })} />);
    const region = screen.getByRole('region', { name: '[ui.admin.sdk.title]' });
    expect(within(region).getByRole('alert').textContent).toBe('Droit manquant pour l\'application Foundry : workflows: write');
    expect(within(region).getByText('[none]')).toBeTruthy();
    expect(within(region).queryByRole('table')).toBeNull();
    rerender(<AdminView viewModel={viewModel({ sdk: sdk({ repository: '  ' }) })} />);
    expect(screen.getByRole('button', { name: '[ui.admin.sdk.give]' }).hasAttribute('disabled')).toBe(true);
    rerender(<AdminView viewModel={viewModel({ sdk: sdk({ giving: true }) })} />);
    expect(screen.getByRole('button', { name: '[ui.admin.sdk.give]' }).hasAttribute('disabled')).toBe(true);
    rerender(<AdminView viewModel={viewModel({ sdk: sdk({ api: '' }) })} />);
    expect(screen.getByRole('button', { name: '[ui.admin.sdk.give]' }).hasAttribute('disabled')).toBe(true);
  });
});

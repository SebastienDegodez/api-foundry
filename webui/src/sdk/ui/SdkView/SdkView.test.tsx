import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { SdkViewModel } from '../useSdkViewModel/useSdkViewModel';
import { SdkView } from './SdkView';

const viewModel = (overrides: Partial<SdkViewModel> = {}): SdkViewModel => ({
  label: key => `[${key}]`,
  lines: {
    cards: [{ language: 'csharp', title: '.NET', state: 'prêt', line: 'Généré par Kiota 1.40.0 dans votre dépôt' }],
    chosen: 'csharp',
    snippetTitle: 'Appeler acme-payments en C#',
    command: 'foundry client generate acme-payments --lang csharp',
    operations: { command: 'foundry client generate acme-payments --ops refunds.create --lang csharp', hint: 'Remplacez refunds.create par les opérations que vous appelez' },
    packages: ['Microsoft.Kiota.Abstractions 2.2.0', 'Microsoft.Kiota.Bundle 2.2.0'],
    snippet: 'var client = new AcmePaymentsClient(adapter);',
  },
  origin: [{ name: 'Contrat', value: 'v2.3.0, en vigueur' }, { name: 'Générateur', value: 'Kiota 1.40.0' }],
  verified: null,
  checked: ['Publié en Native AOT sans avertissement'],
  repositories: [],
  initialising: false,
  initialise: vi.fn(),
  copied: false,
  copy: vi.fn(),
  ...overrides,
});

afterEach(cleanup);

describe('SdkView', () => {
  it('shows the .NET card ready and chosen, the command with its button, the packages and the call of the client (AC-05)', () => {
    const vm = viewModel();
    render(<SdkView viewModel={vm} />);

    expect(screen.getByRole('heading', { name: '[ui.sdk.title]' })).toBeTruthy();
    const card = within(screen.getByRole('list', { name: '[ui.sdk.languages]' })).getByRole('listitem');
    expect([card.getAttribute('aria-current'), card.textContent]).toEqual(['true', '.NET prêtGénéré par Kiota 1.40.0 dans votre dépôt']);
    const snippet = screen.getByRole('article', { name: 'Appeler acme-payments en C#' });
    const command = within(snippet).getByRole('group', { name: '[ui.sdk.command]' });
    expect(within(command).getByRole('code').textContent).toBe('foundry client generate acme-payments --lang csharp');
    expect(within(snippet).getAllByRole('listitem').map(item => item.textContent)).toEqual(['Microsoft.Kiota.Abstractions 2.2.0', 'Microsoft.Kiota.Bundle 2.2.0']);
    expect(within(snippet).getByText('var client = new AcmePaymentsClient(adapter);')).toBeTruthy();
    fireEvent.click(within(command).getByRole('button', { name: '[ui.sdk.copy]' }));
    expect(vm.copy).toHaveBeenCalledWith('foundry client generate acme-payments --lang csharp');
    expect(screen.queryByRole('status')).toBeNull();
  });

  it('shows beside it the command of the operations used, with its own button and what to replace (EP-004-S04 AC-05)', () => {
    const vm = viewModel();
    render(<SdkView viewModel={vm} />);
    const snippet = screen.getByRole('article', { name: 'Appeler acme-payments en C#' });
    const operations = within(snippet).getByRole('group', { name: '[ui.sdk.opsCommand]' });
    expect(within(operations).getByRole('code').textContent).toBe('foundry client generate acme-payments --ops refunds.create --lang csharp');
    const hint = within(snippet).getByText('Remplacez refunds.create par les opérations que vous appelez');
    expect(operations.getAttribute('aria-describedby')).toBe(hint.id);
    fireEvent.click(within(operations).getByRole('button', { name: '[ui.sdk.copyOps]' }));
    expect(vm.copy).toHaveBeenCalledWith('foundry client generate acme-payments --ops refunds.create --lang csharp');
  });

  it('shows no command of the operations used when the API names none by an operationId', () => {
    const vm = viewModel();
    render(<SdkView viewModel={viewModel({ lines: { ...vm.lines!, operations: null } })} />);
    expect(screen.queryByRole('group', { name: '[ui.sdk.opsCommand]' })).toBeNull();
    expect(screen.queryByRole('button', { name: '[ui.sdk.copyOps]' })).toBeNull();
  });

  it('says the command is copied', () => {
    render(<SdkView viewModel={viewModel({ copied: true })} />);
    expect(screen.getByRole('status').textContent).toBe('[ui.sdk.copied]');
  });

  it('says where the client comes from and what is checked before release, even before the generator is read', () => {
    render(<SdkView viewModel={viewModel({ lines: null })} />);
    expect(screen.queryByRole('list', { name: '[ui.sdk.languages]' })).toBeNull();
    const origin = screen.getByRole('region', { name: '[ui.sdk.origin.title]' });
    expect(within(origin).getAllByRole('definition').map(value => value.textContent)).toEqual(['v2.3.0, en vigueur', 'Kiota 1.40.0']);
    const checked = screen.getByRole('region', { name: '[ui.sdk.checked.title]' });
    expect(within(checked).getByRole('listitem').textContent).toBe('Publié en Native AOT sans avertissement');
  });

  it('counts the verified examples replayed against the mock (EP-004-S03 AC-04)', () => {
    render(<SdkView viewModel={viewModel({ verified: { text: '7 exemples vérifiés rejoués contre le mock', unverified: null } })} />);
    const checked = screen.getByRole('region', { name: '[ui.sdk.checked.title]' });
    expect(within(checked).getByText('7 exemples vérifiés rejoués contre le mock')).toBeTruthy();
    expect(within(checked).queryByText('non vérifié')).toBeNull();
  });

  it('flags an API without verified example as not verified, instead of hiding the panel (EP-004-S03 AC-05)', () => {
    render(<SdkView viewModel={viewModel({ verified: { text: '0 exemple vérifié rejoué contre le mock', unverified: 'non vérifié' } })} />);
    const checked = screen.getByRole('region', { name: '[ui.sdk.checked.title]' });
    expect(within(checked).getByText('0 exemple vérifié rejoué contre le mock', { exact: false })).toBeTruthy();
    expect(within(checked).getByText('non vérifié').tagName).toBe('STRONG');
  });

  it('shows the SDK repository an administrator gave to Foundry, to initialise (EP-007 AC-01), and none before', () => {
    const { rerender } = render(<SdkView viewModel={viewModel()} />);
    expect(screen.queryByRole('region', { name: '[ui.sdk.repository.title]' })).toBeNull();
    rerender(<SdkView viewModel={viewModel({ repositories: [{ key: 'github payments-team/acme-payments-sdk-dotnet', text: '.NET · à initialiser',
      repository: 'payments-team/acme-payments-sdk-dotnet', address: null, pullRequest: null, initialise: null }] })} />);
    const region = screen.getByRole('region', { name: '[ui.sdk.repository.title]' });
    expect(within(region).getByRole('listitem').textContent).toBe('.NET · à initialiser payments-team/acme-payments-sdk-dotnet');
    expect(within(region).queryByRole('button')).toBeNull();
    expect(within(region).queryByRole('link')).toBeNull();
  });

  it('links the repository on its forge in a new window, which its name says, whatever its state (EP-007 AC-05, RGAA 13.2)', () => {
    render(<SdkView viewModel={viewModel({ repositories: [{ key: 'github payments-team/acme-payments-sdk-dotnet', text: '.NET · état inconnu : la forge ne répond pas',
      repository: 'payments-team/acme-payments-sdk-dotnet', address: 'https://github.com/payments-team/acme-payments-sdk-dotnet', pullRequest: null, initialise: null }] })} />);
    const region = screen.getByRole('region', { name: '[ui.sdk.repository.title]' });

    const link = within(region).getByRole('link', { name: 'payments-team/acme-payments-sdk-dotnet [ui.sdk.repository.newWindow]' });
    expect(link.getAttribute('href')).toBe('https://github.com/payments-team/acme-payments-sdk-dotnet');
    expect(link.getAttribute('target')).toBe('_blank');
    expect(within(region).getByText('.NET · état inconnu : la forge ne répond pas')).toBeTruthy();
    expect(within(region).queryByRole('button')).toBeNull();
  });

  it('offers the owner team to initialise the repository, with the logo of .NET, disabled while Foundry opens its pull request (EP-007 AC-01, AC-05)', () => {
    const line = { key: 'github payments-team/acme-payments-sdk-dotnet', text: '.NET · à initialiser', repository: 'payments-team/acme-payments-sdk-dotnet',
      address: null, pullRequest: null, initialise: 'csharp' };
    const vm = viewModel({ repositories: [line] });
    const { rerender } = render(<SdkView viewModel={vm} />);
    const region = screen.getByRole('region', { name: '[ui.sdk.repository.title]' });

    fireEvent.click(within(region).getByRole('button', { name: '[ui.sdk.repository.initialise]' }));

    expect(vm.initialise).toHaveBeenCalledWith('csharp');
    rerender(<SdkView viewModel={viewModel({ repositories: [line], initialising: true })} />);
    expect((within(screen.getByRole('region', { name: '[ui.sdk.repository.title]' })).getByRole('button', { name: '[ui.sdk.repository.initialise]' }) as HTMLButtonElement).disabled).toBe(true);
  });

  it('links the pull request of the initialisation while it is open, and offers no second one (EP-007 AC-01, AC-03)', () => {
    render(<SdkView viewModel={viewModel({ repositories: [{ key: 'github payments-team/acme-payments-sdk-dotnet', text: '.NET · initialisation en cours',
      repository: 'payments-team/acme-payments-sdk-dotnet', address: null, pullRequest: 'https://github.com/payments-team/acme-payments-sdk-dotnet/pull/1', initialise: null }] })} />);
    const region = screen.getByRole('region', { name: '[ui.sdk.repository.title]' });

    const link = within(region).getByRole('link', { name: '[ui.sdk.repository.pullRequest] [ui.sdk.repository.newWindow]' });
    expect(link.getAttribute('href')).toBe('https://github.com/payments-team/acme-payments-sdk-dotnet/pull/1');
    expect(link.getAttribute('target')).toBe('_blank');
    expect(within(region).queryByRole('button')).toBeNull();
  });
});

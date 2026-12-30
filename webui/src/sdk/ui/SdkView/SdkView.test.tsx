import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { SdkViewModel } from '../useSdkViewModel/useSdkViewModel';
import { SdkView } from './SdkView';

const viewModel = (overrides: Partial<SdkViewModel> = {}): SdkViewModel => ({
  label: key => `[${key}]`,
  lines: {
    cards: [
      { language: 'csharp', title: 'C#', mentions: { maturity: null, proof: 'Éprouvé par Foundry', proved: true } },
      { language: 'python', title: 'Python', mentions: { maturity: null, proof: 'Éprouvé par Foundry', proved: true } },
      { language: 'dart', title: 'Dart', mentions: { maturity: 'Expérimental chez Kiota', proof: 'Pas encore éprouvé par Foundry', proved: false } },
    ],
    chosen: 'csharp',
    call: {
      title: 'Appeler acme-payments en C#',
      command: 'foundry client generate acme-payments --lang csharp',
      operations: { command: 'foundry client generate acme-payments --ops refunds.create --lang csharp', hint: 'Remplacez refunds.create par les opérations que vous appelez' },
      packages: { title: 'Paquets Kiota à ajouter au projet .NET', install: null, list: ['Microsoft.Kiota.Abstractions 2.2.0', 'Microsoft.Kiota.Bundle 2.2.0'] },
      snippet: 'var client = new AcmePaymentsClient(adapter);',
    },
  },
  origin: [{ name: 'Contrat', value: 'v2.3.0, en vigueur' }, { name: 'Générateur', value: 'Kiota 1.40.0' }],
  verified: null,
  checked: ['Publié en Native AOT sans avertissement'],
  repositories: [],
  initialising: false,
  initialise: vi.fn(),
  choose: vi.fn(),
  copied: false,
  copy: vi.fn(),
  ...overrides,
});

afterEach(cleanup);

describe('SdkView', () => {
  it('shows the card of .NET chosen, the command with its button, the packages and the call of the client (AC-05)', () => {
    const vm = viewModel();
    render(<SdkView viewModel={vm} />);

    expect(screen.getByRole('heading', { name: '[ui.sdk.title]' })).toBeTruthy();
    const cards = screen.getByRole('list', { name: '[ui.sdk.languages]' });
    expect(within(cards).getAllByRole('listitem')[0]?.textContent).toBe('C#Éprouvé par Foundry');
    expect(within(cards).getByRole('button', { name: 'C#', pressed: true })).toBeTruthy();
    const snippet = screen.getByRole('article', { name: 'Appeler acme-payments en C#' });
    const command = within(snippet).getByRole('group', { name: '[ui.sdk.command]' });
    expect(within(command).getByRole('code').textContent).toBe('foundry client generate acme-payments --lang csharp');
    const packages = within(snippet).getByRole('list', { name: 'Paquets Kiota à ajouter au projet .NET' });
    expect(within(packages).getAllByRole('listitem').map(item => item.textContent)).toEqual(['Microsoft.Kiota.Abstractions 2.2.0', 'Microsoft.Kiota.Bundle 2.2.0']);
    expect(within(snippet).getByText('var client = new AcmePaymentsClient(adapter);')).toBeTruthy();
    fireEvent.click(within(command).getByRole('button', { name: '[ui.sdk.copy]' }));
    expect(vm.copy).toHaveBeenCalledWith('foundry client generate acme-payments --lang csharp');
    expect(screen.getByRole('status').textContent).toBe('');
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
    render(<SdkView viewModel={viewModel({ lines: { ...vm.lines!, call: { ...vm.lines!.call!, operations: null } } })} />);
    expect(screen.queryByRole('group', { name: '[ui.sdk.opsCommand]' })).toBeNull();
    expect(screen.queryByRole('button', { name: '[ui.sdk.copyOps]' })).toBeNull();
  });

  it('lets the person choose another language (EP-004-S20, EP-004-S22 AC-02)', () => {
    const vm = viewModel();
    render(<SdkView viewModel={vm} />);
    fireEvent.click(screen.getByRole('button', { name: 'Python', pressed: false }));
    expect(vm.choose).toHaveBeenCalledWith('python');
  });

  it('says of a language what Kiota and Foundry say of it, and still lets the person choose it (AC-03, AC-04)', () => {
    const vm = viewModel();
    render(<SdkView viewModel={vm} />);
    const dart = within(within(screen.getByRole('list', { name: '[ui.sdk.languages]' })).getAllByRole('listitem')[2]!);
    expect(dart.getByText('Expérimental chez Kiota')).toBeTruthy();
    expect(dart.getByText('Pas encore éprouvé par Foundry')).toBeTruthy();
    fireEvent.click(dart.getByRole('button', { name: 'Dart' }));
    expect(vm.choose).toHaveBeenCalledWith('dart');
  });

  it('shows no command while Foundry offers no language', () => {
    const { lines } = viewModel();
    render(<SdkView viewModel={viewModel({ lines: { ...lines!, chosen: null, call: null } })} />);
    expect(screen.queryByRole('article')).toBeNull();
    expect(screen.queryByRole('group')).toBeNull();
  });

  it('gives the command that installs the packages of Python, with its button (EP-004-S20 AC-02)', () => {
    const { lines } = viewModel();
    const install = 'pip install microsoft-kiota-bundle==1.19.1';
    const vm = viewModel({ lines: { ...lines!, chosen: 'python', call: { ...lines!.call!, packages: { title: 'Paquets Kiota à installer', install, list: [] }, snippet: null } } });
    render(<SdkView viewModel={vm} />);
    const packages = screen.getByRole('group', { name: 'Paquets Kiota à installer' });
    expect(within(packages).getByRole('code').textContent).toBe(install);
    fireEvent.click(within(packages).getByRole('button', { name: '[ui.sdk.copyInstall]' }));
    expect(vm.copy).toHaveBeenCalledWith(install);
    expect(screen.queryByText('var client = new AcmePaymentsClient(adapter);')).toBeNull();
  });

  it('says the command is copied', () => {
    render(<SdkView viewModel={viewModel({ copied: true })} />);
    expect(screen.getByRole('status').textContent).toBe('[ui.sdk.copied]');
  });

  it('writes a dash for what Foundry never says of the API', () => {
    render(<SdkView viewModel={viewModel({ origin: [{ name: 'Audit', value: null }] })} />);
    const origin = screen.getByRole('region', { name: '[ui.sdk.origin.title]' });
    expect(within(origin).getByRole('definition').textContent).toBe('–');
  });

  it('says where the client comes from and what is checked before release, even before the generator is read', () => {
    render(<SdkView viewModel={viewModel({ lines: null })} />);
    expect(screen.queryByRole('list', { name: '[ui.sdk.languages]' })).toBeNull();
    const origin = screen.getByRole('region', { name: '[ui.sdk.origin.title]' });
    expect(within(origin).getAllByRole('definition').map(value => value.textContent)).toEqual(['v2.3.0, en vigueur', 'Kiota 1.40.0']);
    const checked = screen.getByRole('region', { name: '[ui.sdk.checked.title]' });
    expect(within(checked).getByRole('listitem').textContent).toBe('Publié en Native AOT sans avertissement');
  });

  it('counts the examples of the API verified on its mock (EP-004-S03 AC-04)', () => {
    render(<SdkView viewModel={viewModel({ verified: { text: '7 exemples de l\'API vérifiés sur son mock', unverified: null } })} />);
    const checked = screen.getByRole('region', { name: '[ui.sdk.checked.title]' });
    expect(within(checked).getByText('7 exemples de l\'API vérifiés sur son mock')).toBeTruthy();
    expect(within(checked).queryByText('non vérifié')).toBeNull();
  });

  it('flags an API without verified example as not verified, instead of hiding the panel (EP-004-S03 AC-05)', () => {
    render(<SdkView viewModel={viewModel({ verified: { text: '0 exemple de l\'API vérifié sur son mock', unverified: 'non vérifié' } })} />);
    const checked = screen.getByRole('region', { name: '[ui.sdk.checked.title]' });
    expect(within(checked).getByText('0 exemple de l\'API vérifié sur son mock', { exact: false })).toBeTruthy();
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
    render(<SdkView viewModel={viewModel({ repositories: [{ key: 'github payments-team/acme-payments-sdk-dotnet', text: '.NET · état inconnu',
      repository: 'payments-team/acme-payments-sdk-dotnet', address: 'https://github.com/payments-team/acme-payments-sdk-dotnet', pullRequest: null, initialise: null }] })} />);
    const region = screen.getByRole('region', { name: '[ui.sdk.repository.title]' });

    const link = within(region).getByRole('link', { name: 'payments-team/acme-payments-sdk-dotnet [ui.sdk.repository.newWindow]' });
    expect(link.getAttribute('href')).toBe('https://github.com/payments-team/acme-payments-sdk-dotnet');
    expect(link.getAttribute('target')).toBe('_blank');
    expect(within(region).getByText('.NET · état inconnu')).toBeTruthy();
    expect(within(region).queryByRole('button')).toBeNull();
  });

  it('offers the owner team to initialise the repository, named after its language, disabled while Foundry opens its pull request (EP-007 AC-01, AC-05)', () => {
    const line = { key: 'github payments-team/acme-payments-sdk-dotnet', text: '.NET · à initialiser', repository: 'payments-team/acme-payments-sdk-dotnet',
      address: null, pullRequest: null, initialise: 'csharp' };
    const python = { ...line, key: 'github payments-team/acme-payments-sdk-python', text: 'Python · à initialiser', repository: 'payments-team/acme-payments-sdk-python', initialise: 'python' };
    const label = (key: string, ...parameters: unknown[]) => `[${[key, ...parameters].join(' ')}]`;
    const vm = viewModel({ repositories: [line, python], label });
    const { rerender } = render(<SdkView viewModel={vm} />);
    const region = screen.getByRole('region', { name: '[ui.sdk.repository.title]' });

    fireEvent.click(within(region).getByRole('button', { name: '[ui.sdk.repository.initialise [ui.sdk.language.csharp]]' }));

    expect(vm.initialise).toHaveBeenCalledWith('csharp');
    fireEvent.click(within(region).getByRole('button', { name: '[ui.sdk.repository.initialise [ui.sdk.language.python]]' }));
    expect(vm.initialise).toHaveBeenLastCalledWith('python');
    rerender(<SdkView viewModel={viewModel({ repositories: [line], label, initialising: true })} />);
    expect((within(screen.getByRole('region', { name: '[ui.sdk.repository.title]' })).getByRole('button', { name: '[ui.sdk.repository.initialise [ui.sdk.language.csharp]]' }) as HTMLButtonElement).disabled).toBe(true);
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

import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { OnboardingView } from './OnboardingView';
import type { OnboardingViewModel } from './useOnboardingViewModel';

const noop = () => {};

const viewModel = (overrides: Partial<OnboardingViewModel> = {}): OnboardingViewModel => ({
  label: key => `[${key}]`,
  skip: noop,
  finish: noop,
  missingRight: null,
  spaceName: 'acme-payments',
  contracts: {
    forge: { value: 'github', options: [{ value: 'github', text: 'GitHub' }, { value: 'azure-devops', text: 'Azure DevOps' }], choose: noop },
    repository: { value: 'payments/order-api', setValue: noop, commit: noop, placeholder: 'payments/order-api' },
    files: { value: '**/openapi.{yaml,json}', setValue: noop, commit: noop },
    found: null,
    truncated: null
  },
  delivery: { value: 'pull-requests', choose: noop, pullRequests: { text: 'Pull requests on GitHub', hint: 'Installs the app' }, install: null, askAdministrator: true },
  microcks: { url: { value: '', setValue: noop }, account: { value: 'foundry-reader', setValue: noop }, connect: noop, skip: noop, connected: null },
  traffic: { collector: 'endpoint: https://foundry:4318', skip: noop, skipped: false },
  capabilities: [
    { key: 'sources', name: 'Sources', without: [{ key: '0', text: 'Files', code: false }], with: [{ key: '0', text: 'Microcks', code: false }], muted: false },
    { key: 'mocks', name: 'Mocks', without: [{ key: '0', text: 'None', code: false }], with: [{ key: '0', text: 'Microcks mocks', code: false }], muted: true },
    { key: 'mapping', name: 'Mapping', with: [{ key: '0', text: 'same', code: false }], muted: false, without: [
      { key: '0', text: 'service.name', code: true }, { key: '1', text: ' or ', code: false }, { key: '2', text: '.foundry/mappings.yaml', code: true }] }
  ],
  ...overrides
});

afterEach(cleanup);

describe('OnboardingView', () => {
  it('writes the header and the steps with their ids and classes', () => {
    const skip = vi.fn();
    const finish = vi.fn();
    const { container } = render(<OnboardingView viewModel={viewModel({ skip, finish })} />);
    expect(container.querySelector('section.onboarding')?.getAttribute('aria-labelledby')).toBe('setup-title');
    expect(container.querySelector('h2#setup-title')?.textContent).toBe('[ui.setup.title]');
    expect([...container.querySelectorAll('.steps > section.step')].map(step => step.getAttribute('aria-labelledby'))).toEqual(
      ['step-space', 'step-contracts', 'step-delivery', 'step-microcks', 'step-traffic', 'step-ai', 'step-compare']);
    expect((container.querySelector('#space-name') as HTMLInputElement).value).toBe('acme-payments');
    expect(container.querySelector('#ask-administrator')).not.toBeNull();
    expect(container.querySelector('#microcks-skipped')).not.toBeNull();
    expect(container.querySelector('pre.collector')?.textContent).toBe('endpoint: https://foundry:4318');
    expect([...container.querySelectorAll('tbody td.muted')].map(cell => cell.textContent)).toEqual(['None']);
    fireEvent.click(container.querySelector('.actions .secondary') as HTMLElement);
    fireEvent.click(container.querySelector('.actions .primary') as HTMLElement);
    expect(skip).toHaveBeenCalledTimes(1);
    expect(finish).toHaveBeenCalledTimes(1);
  });

  it('#879: shows a finished setup without letting who does not manage the settings run it again, and says why', () => {
    const finish = vi.fn();
    render(<OnboardingView viewModel={viewModel({ finish, missingRight: 'The right « Team context: Manage » is missing.' })} />);
    const button = screen.getByRole('button', { name: '[ui.setup.finish]', description: 'The right « Team context: Manage » is missing.' });
    fireEvent.click(button);
    expect(finish).not.toHaveBeenCalled();
  });

  it('writes the names a capability cites as code in the table with and without Microcks', () => {
    const { container } = render(<OnboardingView viewModel={viewModel()} />);
    expect([...container.querySelectorAll('#step-compare ~ table td code')].map(code => code.textContent))
      .toEqual(['service.name', '.foundry/mappings.yaml']);
    expect([...container.querySelectorAll('#step-compare ~ table tbody td')].map(cell => cell.textContent))
      .toContain('service.name or .foundry/mappings.yaml');
  });

  it('commits the repository on leaving it or on Enter, and picks the forge', () => {
    const commit = vi.fn();
    const setValue = vi.fn();
    const choose = vi.fn();
    const base = viewModel().contracts;
    const { container } = render(<OnboardingView viewModel={viewModel({
      contracts: { ...base, forge: { ...base.forge, choose }, repository: { ...base.repository, setValue, commit } }
    })} />);
    const repository = container.querySelector('#repository') as HTMLInputElement;
    fireEvent.change(repository, { target: { value: 'payments/ledger' } });
    expect(setValue).toHaveBeenCalledWith('payments/ledger');
    expect(commit).not.toHaveBeenCalled();
    fireEvent.blur(repository);
    fireEvent.keyDown(repository, { key: 'Enter' });
    expect(commit).toHaveBeenCalledTimes(2);
    fireEvent.change(container.querySelector('#forge') as HTMLSelectElement, { target: { value: 'azure-devops' } });
    expect(choose).toHaveBeenCalledWith('azure-devops');
  });

  it('writes the count found, the truncation, the installation link and Microcks connected', () => {
    const base = viewModel();
    const { container } = render(<OnboardingView viewModel={viewModel({
      contracts: { ...base.contracts, found: { text: '3 contracts found', some: true }, truncated: 'GitHub did not list every file' },
      delivery: { ...base.delivery, install: 'https://github.com/apps/foundry/installations/new', askAdministrator: false },
      microcks: { ...base.microcks, connected: 'Connected to https://microcks.acme.test' }
    })} />);
    expect(container.querySelector('#contracts-found.found[role="status"]')?.textContent).toBe('3 contracts found');
    expect(container.querySelector('#contracts-truncated.hint')?.textContent).toBe('GitHub did not list every file');
    expect(container.querySelector('a.primary')?.getAttribute('href')).toBe('https://github.com/apps/foundry/installations/new');
    expect(container.querySelector('#ask-administrator')).toBeNull();
    expect(container.querySelector('#microcks-connected.recorded')?.textContent).toBe('Connected to https://microcks.acme.test');
    expect(container.querySelector('#microcks-skipped')).toBeNull();
  });
});

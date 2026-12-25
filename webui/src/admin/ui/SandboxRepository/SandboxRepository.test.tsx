import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { SandboxRepositoryViewModel } from '../useSandboxRepositoryViewModel/useSandboxRepositoryViewModel';
import { SandboxRepository } from './SandboxRepository';

const labels: Record<string, string> = { 'ui.admin.sandbox.title': 'Dépôt bac à sable', 'ui.admin.sandbox.none': 'Aucun dépôt', 'ui.admin.sandbox.field.repository': 'Dépôt GitHub' };
const viewModel = (overrides: Partial<SandboxRepositoryViewModel> = {}): SandboxRepositoryViewModel => ({
  label: key => labels[key] ?? key, declared: null, repository: '', typeRepository: vi.fn(), action: 'Déclarer le dépôt', declarable: false, done: '', refusal: null,
  declare: vi.fn(event => event.preventDefault()), ...overrides
});

afterEach(cleanup);

describe('SandboxRepository', () => {
  it('says that none is declared, and declares the one typed', () => {
    const vm = viewModel();
    const { rerender } = render(<SandboxRepository sandbox={vm} />);
    expect(screen.getByRole('region', { name: 'Dépôt bac à sable' }).textContent).toContain('Aucun dépôt');
    expect((screen.getByRole('button', { name: 'Déclarer le dépôt' }) as HTMLButtonElement).disabled).toBe(true);
    fireEvent.change(screen.getByRole('textbox', { name: 'Dépôt GitHub' }), { target: { value: 'acme-org/sandbox' } });
    expect(vm.typeRepository).toHaveBeenCalledWith('acme-org/sandbox');
    rerender(<SandboxRepository sandbox={{ ...vm, repository: 'acme-org/sandbox', declarable: true }} />);
    fireEvent.click(screen.getByRole('button', { name: 'Déclarer le dépôt' }));
    expect(vm.declare).toHaveBeenCalledTimes(1);
  });

  it('shows the one in force, its workflow and its pull requests', () => {
    render(<SandboxRepository sandbox={viewModel({
      done: 'acme-org/sandbox est déclaré',
      declared: { text: 'acme-org/sandbox · déclaré par Thomas', workflow: 'Workflow à fusionner', inPlace: false, links: [{ href: 'https://github.com/acme-org/sandbox/pull/1', text: 'PR du workflow' }] }
    })} />);
    expect(screen.getByRole('link', { name: 'PR du workflow' }).getAttribute('href')).toBe('https://github.com/acme-org/sandbox/pull/1');
    expect(screen.getByText('Workflow à fusionner')).not.toBeNull();
    expect(screen.getByRole('status').textContent).toBe('acme-org/sandbox est déclaré');
  });

  it('shows no list without a pull request, and what was refused', () => {
    render(<SandboxRepository sandbox={viewModel({ refusal: 'Droit manquant', declared: { text: 'acme-org/sandbox', workflow: 'Workflow en place', inPlace: true, links: [] } })} />);
    expect(screen.queryByRole('list')).toBeNull();
    expect(screen.getByRole('alert').textContent).toBe('Droit manquant');
  });
});

import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { CliViewModel } from '../useCliViewModel/useCliViewModel';
import { CliView } from './CliView';

afterEach(cleanup);

const viewModel = (overrides: Partial<CliViewModel> = {}): CliViewModel => ({
  label: key => `[${key}]`,
  apis: ['acme-payments', 'acme-loyalty'], chosenApi: 'acme-payments', chooseApi: vi.fn(),
  operations: ['refunds.create', 'refunds.list'], chosenOperation: 'refunds.create', chooseOperation: vi.fn(),
  call: { command: 'foundry call acme-payments refunds.create pay_1', answer: '201 id rf_1 (mock)' },
  copied: false, copy: vi.fn(),
  benefits: [{ name: 'Mock', value: 'the one target' }],
  outputs: [{ name: '--json', value: 'one document' }], exitCodes: [{ name: '2', value: 'declared error' }], origins: [{ name: 'Contracts', value: '2 APIs' }], onAgents: vi.fn(),
  ...overrides
});

const terminal = (name = 'refunds.create') => screen.getByRole('region', { name });

describe('CliView', () => {
  it('shows the call of the operation and its answer, then what the CLI brings and where it comes from (AC-04)', () => {
    const vm = viewModel();
    render(<CliView viewModel={vm} />);

    expect(screen.getByRole('heading', { level: 2, name: '[ui.cli.title]' })).toBeTruthy();
    expect(within(terminal()).getByText('foundry call acme-payments refunds.create pay_1')).toBeTruthy();
    expect(within(terminal()).getByText('201 id rf_1 (mock)')).toBeTruthy();
    expect(within(screen.getByRole('region', { name: '[ui.cli.brings]' })).getByRole('definition').textContent).toBe('the one target');
    expect(within(screen.getByRole('region', { name: '[ui.cli.output]' })).getByRole('term').textContent).toBe('--json');
    expect(within(screen.getByRole('region', { name: '[ui.cli.exit]' })).getByRole('term').textContent).toBe('2');
    expect(within(screen.getByRole('region', { name: '[ui.cli.exit]' })).getByRole('definition').textContent).toBe('declared error');
    expect(within(screen.getByRole('region', { name: '[ui.cli.origin]' })).getByRole('term').textContent).toBe('Contracts');
    fireEvent.click(within(terminal()).getByRole('button', { name: '[ui.cli.copy]' }));
    expect(vm.copy).toHaveBeenCalledOnce();
    fireEvent.click(screen.getByRole('button', { name: '[ui.cli.back]' }));
    expect(vm.onAgents).toHaveBeenCalledOnce();
  });

  it('chooses another API and another operation', () => {
    const vm = viewModel();
    render(<CliView viewModel={vm} />);

    fireEvent.change(screen.getByRole('combobox', { name: '[ui.cli.api]' }), { target: { value: 'acme-loyalty' } });
    fireEvent.change(screen.getByRole('combobox', { name: '[ui.cli.operation]' }), { target: { value: 'refunds.list' } });
    expect(vm.chooseApi).toHaveBeenCalledWith('acme-loyalty');
    expect(vm.chooseOperation).toHaveBeenCalledWith('refunds.list');
  });

  it('says the command is copied; says it is loading or has no example, without anything to copy', () => {
    const { rerender } = render(<CliView viewModel={viewModel({ copied: true })} />);
    expect(screen.getByRole('status').textContent).toBe('[ui.cli.copied]');

    rerender(<CliView viewModel={viewModel({ call: 'loading', chosenOperation: null })} />);
    expect(within(terminal('[ui.cli.terminal]')).getByText('[ui.cli.loading]')).toBeTruthy();
    rerender(<CliView viewModel={viewModel({ call: null })} />);
    expect(within(terminal()).getByText('[ui.cli.none]')).toBeTruthy();
    expect(within(terminal()).queryByRole('button')).toBeNull();
    rerender(<CliView viewModel={viewModel({ call: 'unread' })} />);
    expect(within(terminal()).queryByText('[ui.cli.none]')).toBeNull();
  });
});

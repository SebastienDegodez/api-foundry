import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { CliViewModel } from '../useCliViewModel/useCliViewModel';
import { resolve } from 'node:path';
import { messageFile } from '../../../testing/messageFile';
import { origins } from '../../application/cli';
import { CliView } from './CliView';

afterEach(cleanup);

const viewModel = (overrides: Partial<CliViewModel> = {}): CliViewModel => ({
  label: key => `[${key}]`,
  apis: ['acme-payments', 'acme-loyalty'], chosenApi: 'acme-payments', chooseApi: vi.fn(),
  operations: ['refunds.create', 'refunds.list'], chosenOperation: 'refunds.create', chooseOperation: vi.fn(),
  call: { command: 'foundry call acme-payments refunds.create pay_1', answer: '201 id rf_1 (mock)' },
  schema: 'foundry call acme-payments refunds.create --schema', copied: null, copy: vi.fn(), copySchema: vi.fn(), agentDoc: 'foundry agent-doc acme-payments', copyAgentDoc: vi.fn(),
  benefits: [{ name: 'Mock', value: 'the one target' }],
  outputs: [{ name: '--json', value: 'one document' }], exitCodes: [{ name: '2', value: 'declared error' }], origins: [{ name: 'Contracts', value: '2 APIs' }], onAgents: vi.fn(), onTokens: vi.fn(),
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
    fireEvent.click(within(screen.getByRole('region', { name: '[ui.cli.token]' })).getByRole('button', { name: '[ui.cli.token.open]' }));
    expect(vm.onTokens).toHaveBeenCalledOnce();
  });

  it.each([
    ['messages_fr', "D'où vient cette CLI", 'écriture désactivée par défaut hors mock'],
    ['messages', 'Where this CLI comes from', 'writing disabled by default outside the mock']
  ])('says where the CLI comes from, with writing off by default outside the mock and the option that allows it (%s, FR-506, AC-05)', (file, panel, announced) => {
    const messages = messageFile(resolve(process.cwd(), '..', `src/Foundry.Infrastructure/Resources/i18n/${file}.properties`));
    const label = (key: string) => messages[key] ?? key;
    render(<CliView viewModel={viewModel({ label, origins: origins(label, null) })} />);

    const origin = within(screen.getByRole('region', { name: panel }));
    expect(origin.getAllByRole('term').at(-1)?.textContent).toBe('--allow-write');
    expect(origin.getAllByRole('definition').at(-1)?.textContent).toContain(announced);
  });

  it('shows the command that describes the operation, even without an example, and says it is copied (AC-05)', () => {
    const vm = viewModel({ call: null, copied: 'schema' });
    const { rerender } = render(<CliView viewModel={vm} />);

    const schema = within(screen.getByRole('region', { name: '[ui.cli.schema]' }));
    expect(schema.getByText('foundry call acme-payments refunds.create --schema')).toBeTruthy();
    fireEvent.click(schema.getByRole('button', { name: '[ui.cli.schema.copy]' }));
    expect(vm.copySchema).toHaveBeenCalledOnce();
    expect(schema.getByRole('status').textContent).toBe('[ui.cli.schema.copied]');

    rerender(<CliView viewModel={viewModel({ schema: null })} />);
    expect(screen.queryByRole('region', { name: '[ui.cli.schema]' })).toBeNull();
  });

  it('shows the command that writes the sheets of the API for an agent, and says it is copied (P5.4, AC-06)', () => {
    const vm = viewModel({ copied: 'agentDoc' });
    const { rerender } = render(<CliView viewModel={vm} />);

    const sheets = within(screen.getByRole('region', { name: '[ui.cli.agentDoc]' }));
    expect(sheets.getByText('foundry agent-doc acme-payments')).toBeTruthy();
    fireEvent.click(sheets.getByRole('button', { name: '[ui.cli.agentDoc.copy]' }));
    expect(vm.copyAgentDoc).toHaveBeenCalledOnce();
    expect(sheets.getByRole('status').textContent).toBe('[ui.cli.agentDoc.copied]');

    rerender(<CliView viewModel={viewModel({ agentDoc: null })} />);
    expect(screen.queryByRole('region', { name: '[ui.cli.agentDoc]' })).toBeNull();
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
    const { rerender } = render(<CliView viewModel={viewModel({ copied: 'call' })} />);
    expect(screen.getAllByRole('status').map(status => status.textContent)).toEqual(['[ui.cli.copied]', '', '']);

    rerender(<CliView viewModel={viewModel({ call: 'loading', chosenOperation: null })} />);
    expect(within(terminal('[ui.cli.terminal]')).getByText('[ui.cli.loading]')).toBeTruthy();
    rerender(<CliView viewModel={viewModel({ call: null })} />);
    expect(within(terminal()).getByText('[ui.cli.none]')).toBeTruthy();
    expect(within(terminal()).queryByRole('button')).toBeNull();
    rerender(<CliView viewModel={viewModel({ call: 'unread' })} />);
    expect(within(terminal()).queryByText('[ui.cli.none]')).toBeNull();
  });
});

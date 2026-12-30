import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { AgentsPage, AgentsViewModel } from '../useAgentsViewModel/useAgentsViewModel';
import { AgentsView } from './AgentsView';

const page: AgentsPage = {
  address: 'https://foundry.acme.local/mcp/api-foundry/catalogue',
  command: 'claude mcp add --transport http api-foundry https://foundry.acme.local/mcp/api-foundry/catalogue',
  pills: ["Contexte d'équipe : checkout-team", 'lecture du catalogue'],
  tools: [{ name: 'search_apis', does: 'Cherche une API du catalogue.', use: 'lecture', writes: false }],
  count: '1 outil · lecture seule sauf mention',
  also: [
    { key: 'llms.txt', text: 'Index du catalogue pour les agents (llms.txt)', address: 'http://foundry/llms.txt' },
    { key: 'context.md', text: 'Contexte Markdown de chaque API, sur sa page', address: null }
  ]
};

const viewModel = (overrides: Partial<AgentsViewModel> = {}): AgentsViewModel => ({
  label: key => `[${key}]`,
  page,
  copied: false,
  copy: vi.fn(),
  agentDoc: 'foundry agent-doc acme-payments',
  agentDocCopied: false,
  copyAgentDoc: vi.fn(),
  onCli: vi.fn(),
  ...overrides
});

afterEach(cleanup);

// Every element is found as a person using assistive technology finds it (RGAA): by its role and accessible name, then
// by its label or text. No CSS selector: an element a test cannot reach that way is not accessible either.
const page$ = () => screen.getByRole('region', { name: '[ui.agents.title]' });
const card = (name: string) => within(page$()).getByRole('article', { name });
const items = (container: HTMLElement, name: string) =>
  within(within(container).getByRole('list', { name })).getAllByRole('listitem');


describe('AgentsView', () => {
  it('AC-01, AC-maquette-1: the title and its sentence, then the card of the server: its address to copy, the connection by authorization flow, the accesses, what else is available', () => {
    render(<AgentsView viewModel={viewModel()} />);

    expect(within(page$()).getByRole('heading', { level: 2, name: '[ui.agents.title]' })).toBeTruthy();
    expect(within(page$()).getByText('[ui.agents.lead]')).toBeTruthy();
    const server = card('[ui.agents.server]');
    expect(within(server).getByText('https://foundry.acme.local/mcp/api-foundry/catalogue')).toBeTruthy();
    expect(within(server).getByRole('button', { name: '[ui.agents.copy]' })).toBeTruthy();
    const steps = items(server, '[ui.agents.connect]');
    expect(steps.map(step => step.firstChild?.textContent))
      .toEqual(['[ui.agents.connect.add]', '[ui.agents.connect.signIn]', '[ui.agents.connect.noToken]']);
    expect(within(steps[0] as HTMLElement).getByText(page.command as string)).toBeTruthy();
    expect(items(server, '[ui.agents.access]').map(pill => pill.textContent)).toEqual(["Contexte d'équipe : checkout-team", 'lecture du catalogue']);
    const also = items(server, '[ui.agents.also]');
    expect(also.map(item => item.textContent)).toEqual(['Index du catalogue pour les agents (llms.txt)', 'Contexte Markdown de chaque API, sur sa page']);
    expect(within(server).getByRole('link', { name: 'Index du catalogue pour les agents (llms.txt)' }).getAttribute('href'))
      .toBe('http://foundry/llms.txt');
    expect(within(also[1] as HTMLElement).queryByRole('link')).toBeNull();
  });

  it('AC-maquette-2: the card of the tools: the count, then one row per tool, its name in code, what it does and its use', () => {
    render(<AgentsView viewModel={viewModel()} />);

    const tools = card('[ui.agents.tools]');
    expect(within(tools).getByRole('heading', { level: 3, name: '[ui.agents.tools]' })).toBeTruthy();
    expect(within(tools).getByText('1 outil · lecture seule sauf mention')).toBeTruthy();
    const table = within(tools).getByRole('table', { name: '[ui.agents.tools]' });
    expect(within(table).getAllByRole('columnheader').map(header => header.textContent))
      .toEqual(['[ui.agents.tool.name]', '[ui.agents.tool.does]', '[ui.agents.tool.use]']);
    const [, ...rows] = within(table).getAllByRole('row');
    expect(rows.map(row => within(row).getAllByRole('cell').map(cell => cell.textContent)))
      .toEqual([['search_apis', 'Cherche une API du catalogue.', 'lecture']]);
    expect(within(table).getByText('search_apis').tagName).toBe('CODE');
  });

  it('copies the address with its button and says it is copied', () => {
    const copy = vi.fn();
    const { getByRole, rerender } = render(<AgentsView viewModel={viewModel({ copy })} />);

    fireEvent.click(getByRole('button', { name: '[ui.agents.copy]' }));
    expect(copy).toHaveBeenCalledOnce();
    rerender(<AgentsView viewModel={viewModel({ copy, copied: true })} />);
    expect(getByRole('button', { name: '[ui.agents.copied]' })).toBeTruthy();
  });

  it('without an address published, says so, and offers neither copy nor command; nothing before the page is read', () => {
    const { rerender } = render(<AgentsView viewModel={viewModel({ page: { ...page, address: null, command: null } })} />);

    const server = card('[ui.agents.server]');
    expect(within(server).getByText('[ui.agents.unpublished]')).toBeTruthy();
    expect(within(server).queryByRole('button', { name: '[ui.agents.copy]' })).toBeNull();
    expect(within(server).queryByText(/claude mcp add/)).toBeNull();
    rerender(<AgentsView viewModel={viewModel({ page: null })} />);
    expect(within(page$()).queryByRole('article')).toBeNull();
    expect(within(page$()).getByRole('heading', { level: 2, name: '[ui.agents.title]' })).toBeTruthy();
  });

  it('a highlighted use for a tool that needs a human review', () => {
    const tools = [...page.tools, { name: 'propose_contract_change', does: 'Propose un changement.', use: 'revue humaine', writes: true }];
    render(<AgentsView viewModel={viewModel({ page: { ...page, tools } })} />);

    const [, , last] = within(screen.getByRole('table', { name: '[ui.agents.tools]' })).getAllByRole('row');
    const use = within(last as HTMLElement).getByText('revue humaine');
    expect(use.classList.contains('writes')).toBe(true);
  });

  it('leads to the page of the command line (FR-501)', () => {
    const onCli = vi.fn();
    render(<AgentsView viewModel={viewModel({ onCli })} />);

    fireEvent.click(within(card('[ui.cli.title]')).getByRole('button', { name: '[ui.agents.cli.open]' }));
    expect(onCli).toHaveBeenCalledOnce();
  });

  it('gives the command that writes the sheets of an API for the agent, to copy; nothing without an API to call (P5.4, AC-06)', () => {
    const vm = viewModel();
    const { rerender } = render(<AgentsView viewModel={vm} />);

    const cli = card('[ui.cli.title]');
    expect(within(cli).getByText('foundry agent-doc acme-payments')).toBeTruthy();
    fireEvent.click(within(cli).getByRole('button', { name: '[ui.cli.agentDoc.copy]' }));
    expect(vm.copyAgentDoc).toHaveBeenCalledOnce();

    rerender(<AgentsView viewModel={viewModel({ agentDocCopied: true })} />);
    expect(within(cli).getByRole('button', { name: '[ui.agents.copied]' })).toBeTruthy();
    rerender(<AgentsView viewModel={viewModel({ agentDoc: null })} />);
    expect(within(cli).queryByRole('heading', { name: '[ui.cli.agentDoc]' })).toBeNull();
  });
});

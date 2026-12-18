import { cleanup, fireEvent, render, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { AgentsPage, AgentsViewModel } from '../useAgentsViewModel/useAgentsViewModel';
import { AgentsView } from './AgentsView';

const page: AgentsPage = {
  address: 'https://foundry.acme.local/mcp/api-foundry/catalogue',
  command: 'claude mcp add --transport http api-foundry https://foundry.acme.local/mcp/api-foundry/catalogue',
  pills: ['checkout-team', 'lecture du catalogue'],
  tools: [{ name: 'search_apis', does: 'Cherche une API du catalogue.', use: 'lecture', review: false }],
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
  ...overrides
});

afterEach(cleanup);

describe('AgentsView', () => {
  it('AC-01, AC-maquette-1: the title and its sentence, then the card of the server: its address to copy, the connection by authorization flow, the accesses, what else is available', () => {
    const { container, getByRole } = render(<AgentsView viewModel={viewModel()} />);

    expect(getByRole('heading', { level: 2 }).textContent).toBe('[ui.agents.title]');
    expect(container.querySelector('.lead')?.textContent).toBe('[ui.agents.lead]');
    const server = container.querySelector('.server') as HTMLElement;
    expect(server.querySelector('code.address')?.textContent).toBe('https://foundry.acme.local/mcp/api-foundry/catalogue');
    expect(within(server).getByRole('button', { name: '[ui.agents.copy]' })).toBeTruthy();
    expect([...server.querySelectorAll('ol.steps > li')].map(step => step.firstChild?.textContent))
      .toEqual(['[ui.agents.connect.add]', '[ui.agents.connect.signIn]', '[ui.agents.connect.noToken]']);
    expect(server.querySelector('ol.steps code')?.textContent).toBe(page.command);
    expect([...server.querySelectorAll('ul.pills > li')].map(pill => pill.textContent)).toEqual(['checkout-team', 'lecture du catalogue']);
    const also = [...server.querySelectorAll('ul.also > li')];
    expect(also.map(item => item.textContent)).toEqual(['Index du catalogue pour les agents (llms.txt)', 'Contexte Markdown de chaque API, sur sa page']);
    expect(also[0]?.querySelector('a')?.getAttribute('href')).toBe('http://foundry/llms.txt');
    expect(also[1]?.querySelector('a')).toBeNull();
  });

  it('AC-maquette-2: the card of the tools: the count, then one row per tool, its name in code, what it does and its use', () => {
    const { container } = render(<AgentsView viewModel={viewModel()} />);

    const tools = container.querySelector('.tools') as HTMLElement;
    expect(tools.querySelector('h3')?.textContent).toBe('[ui.agents.tools]');
    expect(tools.querySelector('.count')?.textContent).toBe('1 outil · lecture seule sauf mention');
    expect([...tools.querySelectorAll('tbody tr')].map(row => [...row.children].map(cell => cell.textContent)))
      .toEqual([['search_apis', 'Cherche une API du catalogue.', 'lecture']]);
    expect(tools.querySelector('tbody code')?.textContent).toBe('search_apis');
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
    const { container, queryByRole, rerender } = render(<AgentsView viewModel={viewModel({ page: { ...page, address: null, command: null } })} />);

    expect(container.querySelector('.server .unpublished')?.textContent).toBe('[ui.agents.unpublished]');
    expect(queryByRole('button', { name: '[ui.agents.copy]' })).toBeNull();
    expect(container.querySelector('ol.steps code')).toBeNull();
    rerender(<AgentsView viewModel={viewModel({ page: null })} />);
    expect(container.querySelector('.server')).toBeNull();
    expect(container.querySelector('h2')?.textContent).toBe('[ui.agents.title]');
  });

  it('a highlighted use for a tool that needs a human review', () => {
    const tools = [...page.tools, { name: 'propose_contract_change', does: 'Propose un changement.', use: 'revue humaine', review: true }];
    const { container } = render(<AgentsView viewModel={viewModel({ page: { ...page, tools } })} />);

    expect(container.querySelector('tbody tr:last-child .use.review')?.textContent).toBe('revue humaine');
  });
});

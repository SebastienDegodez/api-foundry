import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type AgentConnection } from '../../../shared/kernel/foundry';
import { AgentLinkScreen } from '../AgentLinkScreen/AgentLinkScreen';

const address = 'https://foundry.acme.local/mcp/api-foundry/catalogue';
const nadia: AgentConnection = { address, teamContext: 'payments-team', permissions: [], tools: [], alsoAvailable: [] };

afterEach(cleanup);

const open = (given: Partial<Parameters<typeof AgentLinkScreen>[0]> = {}) => {
  const input = { api: { agentConnection: vi.fn(async () => nadia) }, labels: {}, outside: false, onRefusal: vi.fn(), onJoin: vi.fn(), onMore: vi.fn(), copyText: vi.fn(async () => undefined), ...given };
  return { ...input, ...render(<AgentLinkScreen {...input} />) };
};

describe('what « Connecter un agent » opens', () => {
  it('AC-01, AC-02: copies the address, then the command that holds it, and says each time what was copied', async () => {
    const copyText = vi.fn(async (_: string) => undefined);
    open({ copyText });
    const part = await screen.findByRole('group', { name: 'ui.agents.link.address' });
    expect(within(part).getByText(address)).toBeTruthy();
    expect(screen.getByRole('status').textContent).toBe('');
    fireEvent.click(screen.getByRole('button', { name: 'ui.agents.link.address.copy' }));
    await waitFor(() => expect(screen.getByRole('status').textContent).toBe('ui.agents.link.address.copied'));
    fireEvent.click(screen.getByRole('button', { name: 'ui.agents.link.command.copy' }));
    await waitFor(() => expect(screen.getByRole('status').textContent).toBe('ui.agents.link.command.copied'));
    expect(copyText.mock.calls).toEqual([[address], [`claude mcp add --transport http api-foundry ${address}`]]);
  });

  it('leads to what the agent can do', async () => {
    const { onMore } = open();
    fireEvent.click(await screen.findByRole('button', { name: 'ui.agents.link.more' }));
    expect(onMore).toHaveBeenCalledTimes(1);
  });

  it('AC-03: tells a person of no team to join one, and reads nothing', () => {
    const { api, onJoin } = open({ outside: true });
    expect(screen.getByText('ui.agents.link.noTeam')).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: 'ui.top.join' }));
    expect(onJoin).toHaveBeenCalledTimes(1);
    expect(api.agentConnection).not.toHaveBeenCalled();
  });

  it('AC-04: says that the instance publishes no address, with nothing to copy', async () => {
    open({ api: { agentConnection: vi.fn(async () => ({ ...nadia, address: null })) } });
    expect(await screen.findByText('ui.agents.unpublished')).toBeTruthy();
    expect(screen.queryByRole('button', { name: /copy/ })).toBeNull();
  });

  it('hands over the refusal of the reading and the one of the clipboard, and says nothing is copied', async () => {
    const refused = open({ api: { agentConnection: vi.fn(async () => Promise.reject(new FoundryRefusal('Not yours', 'NotYours'))) } });
    await waitFor(() => expect(refused.onRefusal).toHaveBeenCalledTimes(1));
    cleanup();
    const { onRefusal } = open({ copyText: vi.fn(async () => Promise.reject(new Error('denied'))) });
    fireEvent.click(await screen.findByRole('button', { name: 'ui.agents.link.address.copy' }));
    await waitFor(() => expect(onRefusal).toHaveBeenCalledTimes(1));
    expect(screen.getByRole('status').textContent).toBe('');
  });

  it('drops an answer that comes once it is closed', async () => {
    let refuse!: (error: Error) => void;
    const { onRefusal, unmount } = open({ api: { agentConnection: () => new Promise((_, reject) => { refuse = reject; }) } });
    unmount();
    refuse(new Error('late'));
    await Promise.resolve();
    expect(onRefusal).not.toHaveBeenCalled();
  });
});

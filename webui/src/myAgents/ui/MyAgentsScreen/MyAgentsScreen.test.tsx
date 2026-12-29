import { resolve } from 'node:path';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type AgentInService } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { MyAgentsScreen } from './MyAgentsScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// jsdom has no showModal: the window opens without making the page inert, which Playwright checks.
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) { this.setAttribute('open', ''); };
});
afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const agent = (client: string, space: string, mayPropose: boolean, changes: Partial<AgentInService> = {}): AgentInService => ({
  id: `k.${client}`, client, person: 'Karim', rights: { space, mayPropose, givenAt: '2027-01-12T09:00:00' }, lastUsedAt: '2027-01-14T10:15:00', lastUseUnknown: false, ...changes
});

// The agents Foundry holds: what the page changes, the next reading tells.
function mount(held: AgentInService[], overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  let agents = held;
  const letAgentPropose = vi.fn(async (id: string, mayPropose: boolean) => {
    agents = agents.map(one => (one.id === id ? { ...one, rights: { ...one.rights, mayPropose } } : one));
  });
  const disconnectAgent = vi.fn(async (id: string) => {
    agents = agents.filter(one => one.id !== id);
  });
  const onRefusal = vi.fn();
  const onConnect = vi.fn();
  const api = fakeFoundryApi({ myAgents: async () => ({ agents }), letAgentPropose, disconnectAgent, ...overrides });
  render(<MyAgentsScreen api={api} labels={labels} spaces={[{ id: 'payments-team', text: 'Équipe Paiements' }]} onRefusal={onRefusal} onConnect={onConnect} />);
  return { letAgentPropose, disconnectAgent, onRefusal, onConnect };
}

const card = (name: string) => screen.findByRole('article', { name });
const button = (name: string) => screen.getByRole('button', { name });

describe('« Mes agents »', () => {
  it('AC-01: shows each agent with its space, its rights and its last activity', async () => {
    mount([agent('claude-code', 'payments-team', true), agent('-', 'quitté', false, { lastUsedAt: null }), agent('recette', 'payments-team', false, { lastUsedAt: null, lastUseUnknown: true })]);
    const first = within(await card('claude-code'));
    expect(first.getByText('Équipe Paiements · droits donnés le 2027-01-12')).toBeTruthy();
    expect(first.getByText('Dernière activité : 2027-01-14 à 10:15')).toBeTruthy();
    expect(first.getAllByRole('row').slice(1).map(row => row.textContent)).toEqual(['Lire les APIOuiTant qu\'il est connecté', 'Proposer des exemplesOuiRetirer']);
    const unnamed = within(await card('Agent sans nom'));
    expect(unnamed.getByText('quitté · droits donnés le 2027-01-12')).toBeTruthy();
    expect(unnamed.getByText('Dernière activité : aucune')).toBeTruthy();
    expect(within(await card('recette')).getByText('Dernière activité : inconnue, Foundry ne peut pas la lire')).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Répondre' })).toBeNull();
  });

  it('AC-02: takes the right to propose back, then gives it again', async () => {
    const { letAgentPropose } = mount([agent('claude-code', 'payments-team', true)]);
    await card('claude-code');
    fireEvent.click(button('Retirer à claude-code le droit de proposer'));
    fireEvent.click(await screen.findByRole('button', { name: 'Donner à claude-code le droit de proposer' }));
    await screen.findByRole('button', { name: 'Retirer à claude-code le droit de proposer' });
    expect(letAgentPropose.mock.calls).toEqual([['k.claude-code', false], ['k.claude-code', true]]);
    expect(screen.getByRole('status').textContent).toBe('claude-code peut maintenant proposer.');
  });

  it('writes a refused change on the agent it is about, and changes nothing twice', async () => {
    let refuse = (_: Error) => {};
    const letAgentPropose = vi.fn(() => new Promise<void>((_, reject) => { refuse = reject; }));
    mount([agent('claude-code', 'payments-team', false), agent('recette', 'payments-team', false)], { letAgentPropose });
    await card('claude-code');
    fireEvent.click(button('Donner à claude-code le droit de proposer'));
    fireEvent.click(button('Donner à recette le droit de proposer'));
    refuse(new FoundryRefusal('sent', 'ReaderMayNotChange', ['payments-team']));
    await waitFor(() => expect(within(screen.getByRole('article', { name: 'claude-code' })).getByRole('alert').textContent).toContain('payments-team'));
    expect(within(await card('recette')).queryByRole('alert')).toBeNull();
    expect(letAgentPropose).toHaveBeenCalledExactlyOnceWith('k.claude-code', true);
  });

  it('AC-03: disconnects an agent once the person confirms', async () => {
    const { disconnectAgent } = mount([agent('claude-code', 'payments-team', true)]);
    await card('claude-code');
    fireEvent.click(button('Déconnecter claude-code'));
    fireEvent.click(button('Garder cet agent'));
    expect(disconnectAgent).not.toHaveBeenCalled();
    fireEvent.click(button('Déconnecter claude-code'));
    const confirmation = within(screen.getByRole('dialog', { name: 'Déconnecter claude-code' }));
    expect(confirmation.getByText('Sa prochaine requête sera refusée.')).toBeTruthy();
    fireEvent.click(confirmation.getByRole('button', { name: 'Déconnecter claude-code' }));
    expect(await screen.findByText(/^Aucun agent n'est connecté\./)).toBeTruthy();
    expect(disconnectAgent).toHaveBeenCalledExactlyOnceWith('k.claude-code');
    expect(screen.getByRole('status').textContent).toBe('claude-code est déconnecté.');
  });

  it('says the last thing done, whatever was done before', async () => {
    mount([agent('claude-code', 'payments-team', true), agent('recette', 'payments-team', true)]);
    await card('claude-code');
    fireEvent.click(button('Déconnecter claude-code'));
    fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Déconnecter claude-code' }));
    await waitFor(() => expect(screen.getByRole('status').textContent).toBe('claude-code est déconnecté.'));
    fireEvent.click(button('Retirer à recette le droit de proposer'));
    await waitFor(() => expect(screen.getByRole('status').textContent).toBe('recette ne peut plus proposer.'));
  });

  it.each(['Retirer à claude-code le droit de proposer', 'Déconnecter claude-code'])('reads the list again when the agent is already gone (%s)', async name => {
    const gone = async () => Promise.reject(new FoundryRefusal('sent', 'AgentNotFound'));
    const myAgents = vi.fn().mockResolvedValueOnce({ agents: [agent('claude-code', 'payments-team', true)] }).mockResolvedValue({ agents: [] });
    mount([], { myAgents, letAgentPropose: gone, disconnectAgent: gone });
    await card('claude-code');
    fireEvent.click(button(name));
    const dialog = screen.queryByRole('dialog');
    if (dialog) {
      fireEvent.click(within(dialog).getByRole('button', { name }));
      expect((await within(dialog).findByRole('alert')).textContent).toMatch(/^Aucun agent connecté/);
    }
    await waitFor(() => expect(screen.queryByRole('article')).toBeNull());
    expect(myAgents).toHaveBeenCalledTimes(2);
  });

  it.each([[1, '1 agent attend votre réponse.'], [2, '2 agents attendent votre réponse.']])('leads to the %i agents that wait', async (count, text) => {
    const waiting = Array.from({ length: count }, (_, index) => ({ client: `agent-${index}`, askedAt: '2027-01-12T09:00:00Z' }));
    const { onConnect } = mount([], { waitingAgents: async () => ({ agents: waiting, spaces: [], hasConnected: false }) });
    expect((await screen.findByText(text)).textContent).toContain('Répondre');
    fireEvent.click(button('Répondre'));
    expect(onConnect).toHaveBeenCalledOnce();
  });

  it('leaves to the shell a list Foundry cannot read, and says nothing of those that wait when it cannot tell', async () => {
    const refused = async () => Promise.reject(new FoundryRefusal('sent', 'AgentConnectionsUnreadable'));
    const { onRefusal } = mount([], { myAgents: refused, waitingAgents: refused });
    await waitFor(() => expect(onRefusal).toHaveBeenCalledExactlyOnceWith(expect.objectContaining({ reason: 'AgentConnectionsUnreadable' })));
    expect(screen.queryByRole('article')).toBeNull();
  });
});

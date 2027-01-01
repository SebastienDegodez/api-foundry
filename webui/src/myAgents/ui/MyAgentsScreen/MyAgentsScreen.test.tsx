import { resolve } from 'node:path';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type AgentCall, type AgentHistory, type AgentInService } from '../../../shared/kernel/foundry';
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
  id: `k.${client}`, client, person: 'Karim', rights: { space, mayPropose, givenAt: '2027-01-12T09:00:00', administration: null }, lastUsedAt: '2027-01-14T10:15:00', lastUseUnknown: false, ...changes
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
    expect(first.getAllByRole('row').slice(1).map(row => row.textContent)).toEqual(['Lire les APIOuiTant qu\'il est connecté', 'Proposer des exemples et des changements de contratOuiRetirer', 'AdministrerNonVous n\'administrez rien ici']);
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

  describe('what an agent administers (A6.8)', () => {
    const waitingAgents = async () => ({
      agents: [], hasConnected: true, spaces: [{ id: 'payments-team', mayPropose: true, managesRoles: false, managedApis: ['cart-api', 'refunds-api'] }]
    });
    const administering = (api: string | null) => agent('claude-code', 'payments-team', true, {
      rights: { space: 'payments-team', mayPropose: true, givenAt: '2027-01-12T09:00:00', administration: { api, lastDay: '2027-01-19' } }
    });

    it('is given on the card, one thing chosen by the person, never in advance', async () => {
      const giveAgentAdministration = vi.fn(async () => undefined);
      const myAgents = vi.fn().mockResolvedValueOnce({ agents: [agent('claude-code', 'payments-team', true)] }).mockResolvedValue({ agents: [administering('cart-api')] });
      mount([], { waitingAgents, myAgents, giveAgentAdministration });
      fireEvent.click(await screen.findByRole('button', { name: 'Donner à claude-code quelque chose à administrer' }));
      const form = within(screen.getByRole('form', { name: 'Donner à claude-code quelque chose à administrer' }));
      expect([form.getByRole<HTMLButtonElement>('button', { name: 'Donner ce droit' }).disabled, form.queryByRole('radio', { checked: true })]).toEqual([true, null]);
      expect(form.queryByRole('radio', { name: /rôles/ })).toBeNull();
      fireEvent.click(form.getByRole('radio', { name: 'Gérer une API' }));
      fireEvent.change(form.getByRole('combobox', { name: 'Pendant' }), { target: { value: '14' } });
      fireEvent.click(form.getByRole('button', { name: 'Donner ce droit' }));
      expect(await screen.findByText('Gérer cart-api, jusqu\'au 2027-01-19')).toBeTruthy();
      expect(giveAgentAdministration).toHaveBeenCalledExactlyOnceWith('k.claude-code', { charge: 'api', api: 'cart-api', days: 14 });
      expect(screen.getByRole('status').textContent).toBe('claude-code administre ce que vous lui avez donné.');
      expect(screen.queryByRole('form')).toBeNull();
    });

    it('is taken back at once', async () => {
      const withdrawAgentAdministration = vi.fn(async () => undefined);
      const myAgents = vi.fn().mockResolvedValueOnce({ agents: [administering(null)] }).mockResolvedValue({ agents: [agent('claude-code', 'payments-team', true)] });
      mount([], { waitingAgents, myAgents, withdrawAgentAdministration });
      expect(await screen.findByText('Gérer les rôles de l\'espace, jusqu\'au 2027-01-19')).toBeTruthy();
      fireEvent.click(button('Retirer à claude-code ce qu\'il administre'));
      expect(await screen.findByRole('button', { name: 'Donner à claude-code quelque chose à administrer' })).toBeTruthy();
      expect(withdrawAgentAdministration).toHaveBeenCalledExactlyOnceWith('k.claude-code');
      expect(screen.getByRole('status').textContent).toBe('claude-code n\'administre plus rien.');
    });

    it('chooses nothing for the next agent, nor when the form opens again', async () => {
      mount([agent('claude-code', 'payments-team', true), agent('assistant', 'payments-team', true)], { waitingAgents });
      const open = async (client: string) => fireEvent.click(await screen.findByRole('button', { name: `Donner à ${client} quelque chose à administrer` }));
      const chosen = () => screen.getByRole<HTMLInputElement>('radio', { name: 'Gérer une API' }).checked;
      await open('claude-code');
      fireEvent.click(screen.getByRole('radio', { name: 'Gérer une API' }));
      await open('assistant');
      expect(chosen()).toBe(false);
      fireEvent.click(screen.getByRole('radio', { name: 'Gérer une API' }));
      await open('assistant');
      await open('assistant');
      expect(chosen()).toBe(false);
    });

    it('says nothing of what the person administers when it cannot be read', async () => {
      mount([agent('claude-code', 'payments-team', true)], { waitingAgents: async () => Promise.reject(new Error('down')) });
      expect(await screen.findByText('claude-code')).toBeTruthy();
      expect(screen.queryByText('Vous n\'administrez rien ici')).toBeNull();
    });

    it('keeps the form open when Foundry refuses, and closes it on a second click', async () => {
      mount([agent('claude-code', 'payments-team', true)], { waitingAgents, giveAgentAdministration: async () => Promise.reject(new FoundryRefusal('sent', 'ApiManagementMissing', ['payments-team'])) });
      const give = await screen.findByRole('button', { name: 'Donner à claude-code quelque chose à administrer' });
      fireEvent.click(give);
      fireEvent.click(screen.getByRole('radio', { name: 'Gérer une API' }));
      fireEvent.click(button('Donner ce droit'));
      expect((await screen.findByRole('alert')).textContent).toContain('payments-team');
      expect(screen.getByRole<HTMLInputElement>('radio', { name: 'Gérer une API' }).checked).toBe(true);
      fireEvent.click(give);
      expect(screen.queryByRole('form')).toBeNull();
    });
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
      expect((await within(dialog).findByRole('alert')).textContent).toMatch(/^Cet agent n'est pas connecté/);
    }
    await waitFor(() => expect(screen.queryByRole('article')).toBeNull());
    expect(myAgents).toHaveBeenCalledTimes(2);
  });

  describe('what an agent did (A6.11)', () => {
    const call = (operation: string, target: string | null, right: AgentCall['right'], outcome: AgentCall['outcome']): AgentCall => ({ at: '2027-01-14T10:15:00', operation, target, right, outcome });
    const open = async (name: string) => {
      await card(name);
      fireEvent.click(button(`Ce que ${name} a fait`));
    };
    const cells = async () => within(await screen.findByRole('table', { name: 'Ce que claude-code a fait' })).getAllByRole('row').slice(1)
      .map(row => [...row.children].map(cell => cell.textContent));

    it('AC-01, AC-02: tells each call, refused ones included, then closes', async () => {
      const agentHistory = vi.fn(async () => ({
        calls: [
          call('POST /api/admin/team-spaces/{space}/roles', 'payments-team', null, 'refused'), call('PUT /api/portal/apis/{name}/visibility', 'cart-api', 'administration', 'done'), call('GET /api/portal/apis/{name}/context.md', 'cart-api', 'reading', 'done'),
          call('POST /api/proposals', null, 'generation', 'failed'), call('GET /api/proposals/{id}', 'p-1', 'reading', 'done'), call('unknown', null, null, 'failed')
        ],
        page: { number: 1, size: 30, total: 5 }
      }));
      mount([agent('claude-code', 'payments-team', true)], { agentHistory });
      await open('claude-code');
      expect(await cells()).toEqual([
        ['2027-01-14 à 10:15', 'Autre appel : POST /api/admin/team-spaces/{space}/roles', 'payments-team', 'Aucun', 'Refusé'],
        ['2027-01-14 à 10:15', 'Changer qui voit une API', 'cart-api', 'Administrer', 'Fait'],
        ['2027-01-14 à 10:15', 'Lire une API', 'cart-api', 'Lire les API', 'Fait'],
        ['2027-01-14 à 10:15', 'Proposer des exemples', 'Rien de précis', 'Proposer des exemples et des changements de contrat', 'Sans résultat'],
        ['2027-01-14 à 10:15', 'Lire une proposition', 'p-1', 'Lire les API', 'Fait'],
        ['2027-01-14 à 10:15', 'Une adresse ou une méthode que Foundry n\'a pas', 'Rien de précis', 'Aucun', 'Sans résultat']
      ]);
      expect(agentHistory).toHaveBeenCalledExactlyOnceWith('k.claude-code', 1);
      expect(screen.queryByRole('button', { name: 'Plus anciens' })).toBeNull();
      expect(button('Ce que claude-code a fait').getAttribute('aria-expanded')).toBe('true');
      fireEvent.click(button('Ce que claude-code a fait'));
      expect(screen.queryByRole('region', { name: 'Ce que claude-code a fait' })).toBeNull();
    });

    it('turns the pages', async () => {
      const agentHistory = vi.fn(async (_: string, number: number) => ({ calls: [call('GET /api/portal/search', `page-${number}`, 'reading', 'done')], page: { number, size: 30, total: 31 } }));
      mount([agent('claude-code', 'payments-team', true)], { agentHistory });
      await open('claude-code');
      expect(await screen.findByText('Page 1 sur 2')).toBeTruthy();
      fireEvent.click(button('Plus récents'));
      fireEvent.click(button('Plus anciens'));
      expect(await screen.findByText('page-2')).toBeTruthy();
      fireEvent.click(button('Plus anciens'));
      fireEvent.click(button('Plus récents'));
      expect(await screen.findByText('page-1')).toBeTruthy();
      expect(agentHistory.mock.calls.map(([, page]) => page)).toEqual([1, 2, 1]);
    });

    it('shows that of the last agent opened, whatever answers late', async () => {
      const answers = new Map<string, (history: AgentHistory) => void>();
      mount([agent('claude-code', 'payments-team', true), agent('recette', 'payments-team', true)], { agentHistory: id => new Promise(resolve => { answers.set(id, resolve); }) });
      const page = { number: 1, size: 30, total: 1 };
      await open('claude-code');
      await open('recette');
      answers.get('k.recette')!({ calls: [call('GET /api/portal/search', 'of-recette', 'reading', 'done')], page });
      answers.get('k.claude-code')!({ calls: [call('GET /api/portal/search', 'of-claude', 'reading', 'done')], page });
      expect(await screen.findByText('of-recette')).toBeTruthy();
      expect(screen.queryByText('of-claude')).toBeNull();
    });

    it('says that nothing is kept, or that Foundry cannot read it', async () => {
      mount([agent('claude-code', 'payments-team', true)]);
      await open('claude-code');
      expect(await screen.findByText('Aucun appel gardé ces 90 derniers jours.')).toBeTruthy();
      cleanup();
      mount([agent('claude-code', 'payments-team', true)], { agentHistory: async () => Promise.reject(new FoundryRefusal('sent', 'AgentHistoryUnreadable')) });
      await open('claude-code');
      expect((await screen.findByRole('alert')).textContent).toMatch(/^Foundry ne peut pas lire ce que cet agent a fait/);
    });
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

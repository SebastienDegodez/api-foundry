import { resolve } from 'node:path';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type WaitingAgents } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { ConnectAgentScreen } from './ConnectAgentScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const ASKED = '?client_id=foundry-mcp&redirect_uri=https%3A%2F%2Fmcp%2Fback&response_type=code&state=7f';
const PROVIDER = 'https://sso.acme.example/authorize?state=7f';
const waiting = (...clients: string[]): WaitingAgents => ({
  agents: clients.map(client => ({ client, askedAt: '2027-01-12T09:00:00Z' })),
  spaces: [
    { id: 'loyalty', mayPropose: false, managesRoles: false, managedApis: [] }, { id: 'payments-team', mayPropose: true, managesRoles: true, managedApis: ['cart-api', 'refunds-api'] }
  ],
  hasConnected: false
});

function mount(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, search = ASKED) {
  const leaveTo = vi.fn();
  const connectAgent = vi.fn(async () => undefined);
  const refuseAgent = vi.fn(async () => undefined);
  const agentSignIn = vi.fn(async () => PROVIDER);
  const api = fakeFoundryApi({ waitingAgents: async () => waiting('claude-code'), connectAgent, refuseAgent, agentSignIn, ...overrides });
  render(<ConnectAgentScreen api={api} labels={labels} search={search} leaveTo={leaveTo} />);
  return { leaveTo, connectAgent, refuseAgent, agentSignIn };
}

const box = (name: string) => screen.getByRole<HTMLInputElement>('checkbox', { name });
const button = (name: string) => screen.getByRole<HTMLButtonElement>('button', { name });

describe('« Connecter un agent »', () => {
  it('AC-01: gives only what is ticked, for one space, then goes on to the provider', async () => {
    const { leaveTo, connectAgent, agentSignIn } = mount();
    fireEvent.change(await screen.findByRole('combobox', { name: 'Espace' }), { target: { value: 'payments-team' } });
    expect(screen.getByText(/^claude-code demande à travailler/)).toBeTruthy();
    expect([box('Lire les API').checked, box('Proposer des exemples et des changements de contrat').checked]).toEqual([true, false]);
    fireEvent.click(button('Connecter avec 1 droit'));
    await waitFor(() => expect(leaveTo).toHaveBeenCalledExactlyOnceWith(PROVIDER));
    expect(connectAgent).toHaveBeenCalledExactlyOnceWith({ client: 'claude-code', space: 'payments-team', mayPropose: false });
    expect(agentSignIn).toHaveBeenCalledExactlyOnceWith(ASKED.slice(1));
  });

  it('reads with what it proposes, and gives nothing when nothing is ticked', async () => {
    const { connectAgent } = mount();
    fireEvent.change(await screen.findByRole('combobox', { name: 'Espace' }), { target: { value: 'payments-team' } });
    fireEvent.click(box('Lire les API'));
    expect(button('Connecter sans droit').disabled).toBe(true);
    fireEvent.click(box('Proposer des exemples et des changements de contrat'));
    expect([box('Lire les API').checked, box('Lire les API').disabled]).toEqual([true, true]);
    fireEvent.click(button('Connecter avec 2 droits'));
    await waitFor(() => expect(connectAgent).toHaveBeenCalledExactlyOnceWith({ client: 'claude-code', space: 'payments-team', mayPropose: true }));
  });

  it('AC-03: does not let an agent propose where the person only reads', async () => {
    mount();
    expect(await screen.findByRole('combobox', { name: 'Espace' })).toHaveProperty('value', 'loyalty');
    expect(box('Proposer des exemples et des changements de contrat').disabled).toBe(true);
    expect(screen.getByText('Vous lisez cet espace, sans le modifier : votre agent non plus.')).toBeTruthy();
  });

  describe('what it administers (A6.8)', () => {
    const radio = (name: string) => screen.getByRole<HTMLInputElement>('radio', { name });
    const choose = async (space: string) => fireEvent.change(await screen.findByRole('combobox', { name: 'Espace' }), { target: { value: space } });

    it('chooses nothing in advance, and offers nothing where the person administers nothing', async () => {
      mount();
      await screen.findByRole('combobox', { name: 'Espace' });
      expect(screen.queryByRole('group', { name: 'Administrer' })).toBeNull();
      await choose('payments-team');
      expect([radio('Ne rien administrer').checked, radio('Gérer une API').checked, radio('Gérer les rôles de l\'espace').checked]).toEqual([true, false, false]);
      expect(screen.queryByRole('combobox', { name: 'Pendant' })).toBeNull();
    });

    it('gives one API for a week, unless the person says another one or another length', async () => {
      const { connectAgent } = mount();
      await choose('payments-team');
      fireEvent.click(radio('Gérer une API'));
      expect(screen.getByRole<HTMLSelectElement>('combobox', { name: 'Pendant' }).value).toBe('7');
      expect([...screen.getByRole<HTMLSelectElement>('combobox', { name: 'Pendant' }).options].map(option => option.text)).toEqual(['1 jour', '7 jours', '14 jours', '30 jours']);
      fireEvent.change(screen.getByRole('combobox', { name: 'API' }), { target: { value: 'refunds-api' } });
      fireEvent.click(button('Connecter avec 2 droits'));
      await waitFor(() => expect(connectAgent).toHaveBeenCalledExactlyOnceWith({
        client: 'claude-code', space: 'payments-team', mayPropose: false, administration: { charge: 'api', api: 'refunds-api', days: 7 }
      }));
    });

    it('counts three rights, and gives the roles for the days chosen', async () => {
      const { connectAgent } = mount();
      await choose('payments-team');
      fireEvent.click(box('Proposer des exemples et des changements de contrat'));
      fireEvent.click(radio('Gérer les rôles de l\'espace'));
      expect(screen.queryByRole('combobox', { name: 'API' })).toBeNull();
      fireEvent.change(screen.getByRole('combobox', { name: 'Pendant' }), { target: { value: '30' } });
      fireEvent.click(button('Connecter avec 3 droits'));
      await waitFor(() => expect(connectAgent).toHaveBeenCalledExactlyOnceWith({ client: 'claude-code', space: 'payments-team', mayPropose: true, administration: { charge: 'roles', days: 30 } }));
    });

    it('reads with what it administers', async () => {
      mount();
      await choose('payments-team');
      fireEvent.click(box('Lire les API'));
      fireEvent.click(radio('Gérer une API'));
      expect([box('Lire les API').checked, box('Lire les API').disabled]).toEqual([true, true]);
      expect(button('Connecter avec 2 droits').disabled).toBe(false);
    });

    it('drops the choice with the agent it was made for', async () => {
      mount({ waitingAgents: async () => waiting('claude-code', 'assistant') });
      await choose('payments-team');
      fireEvent.click(radio('Gérer une API'));
      fireEvent.change(screen.getByRole('combobox', { name: 'Agent' }), { target: { value: 'assistant' } });
      expect(radio('Ne rien administrer').checked).toBe(true);
    });

    it('drops the choice with the space it was made for', async () => {
      const { connectAgent } = mount();
      await choose('payments-team');
      fireEvent.click(radio('Gérer les rôles de l\'espace'));
      await choose('loyalty');
      fireEvent.click(button('Connecter avec 1 droit'));
      await waitFor(() => expect(connectAgent).toHaveBeenCalledExactlyOnceWith({ client: 'claude-code', space: 'loyalty', mayPropose: false }));
    });
  });

  it('AC-04: refuses, and the browser goes nowhere', async () => {
    const { leaveTo, refuseAgent, connectAgent } = mount();
    fireEvent.click(await screen.findByRole('button', { name: 'Refuser' }));
    expect(await screen.findByRole('heading', { name: 'Connexion refusée' })).toBeTruthy();
    expect(refuseAgent).toHaveBeenCalledExactlyOnceWith('claude-code');
    expect([connectAgent.mock.calls.length, leaveTo.mock.calls.length]).toEqual([0, 0]);
  });

  it('offers nothing from the link of somebody else', async () => {
    const { leaveTo } = mount({ waitingAgents: async () => waiting() });
    expect(await screen.findByRole('heading', { name: 'Aucun agent ne vous attend' })).toBeTruthy();
    expect(screen.queryByRole('button')).toBeNull();
    expect(leaveTo).not.toHaveBeenCalled();
  });

  it('goes on for an agent already connected, on a click alone: the link may be that of somebody else', async () => {
    const { leaveTo } = mount({ waitingAgents: async () => ({ ...waiting(), hasConnected: true }) });
    const goOn = await screen.findByRole('button', { name: 'Continuer' });
    expect(screen.getByText(/Si quelqu'un d'autre vous a envoyé ce lien/)).toBeTruthy();
    expect(leaveTo).not.toHaveBeenCalled();
    fireEvent.click(goOn);
    await waitFor(() => expect(leaveTo).toHaveBeenCalledExactlyOnceWith(PROVIDER));
  });

  it('chooses among several agents, and stays when the person opened the page by themselves', async () => {
    const { connectAgent, agentSignIn } = mount({ waitingAgents: async () => waiting('claude-code', 'assistant') }, '');
    fireEvent.change(await screen.findByRole('combobox', { name: 'Agent' }), { target: { value: 'assistant' } });
    fireEvent.click(button('Connecter avec 1 droit'));
    expect(await screen.findByRole('heading', { name: 'Votre agent est connecté' })).toBeTruthy();
    expect(connectAgent).toHaveBeenCalledExactlyOnceWith({ client: 'assistant', space: 'loyalty', mayPropose: false });
    expect(agentSignIn).not.toHaveBeenCalled();
  });

  it('says why Foundry refuses, and keeps what was ticked', async () => {
    mount({ connectAgent: async () => { throw new FoundryRefusal('gone', 'AgentNotWaiting'); } });
    fireEvent.click(await screen.findByRole('button', { name: 'Connecter avec 1 droit' }));
    expect((await screen.findByRole('alert')).textContent).toMatch(/^Cet agent ne vous attend plus/);
    expect(box('Lire les API').checked).toBe(true);
  });
});

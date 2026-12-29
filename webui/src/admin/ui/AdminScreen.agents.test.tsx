import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type AgentInService } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { messageFile } from '../../testing/messageFile';
import { AdminScreen } from './AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// jsdom has no showModal: the window opens without making the page inert, which Playwright checks.
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) { this.setAttribute('open', ''); };
});
afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const agent = (person: string, mayPropose: boolean): AgentInService =>
  ({ id: `k.${person}`, client: 'claude-code', person, rights: { space: 'paiements', mayPropose, administration: mayPropose ? { api: null, lastDay: '2027-01-19' } : null, givenAt: '2027-01-12T09:00:00Z' }, lastUsedAt: null, lastUseUnknown: false });

const mount = (overrides: Parameters<typeof fakeFoundryApi>[0]) =>
  render(<AdminScreen api={fakeFoundryApi(overrides)} saveFile={vi.fn()} labels={labels} onNamed={vi.fn()} onMembers={vi.fn()} onBack={vi.fn()} onRefusal={vi.fn()} />);
const zone = async () => within(await screen.findByRole('region', { name: 'Agents connectés' }));

describe('the zone « Agents connectés » of the Administration (A6.10)', () => {
  it('AC-03: Nadia sees whose each agent is, and disconnects that of Karim', async () => {
    const instanceAgents = vi.fn().mockResolvedValueOnce({ agents: [agent('Karim', true), agent('Omar', false)] }).mockResolvedValue({ agents: [agent('Omar', false)] });
    const disconnectAgent = vi.fn(async (_id: string) => undefined);
    mount({ instanceAgents, disconnectAgent });
    const rows = (await zone()).getAllByRole('row').slice(1).map(row => row.textContent);
    expect(rows).toEqual(['claude-codeKarimpaiementsLire, proposer · Gérer les rôles de l\'espace, jusqu\'au 2027-01-19aucuneCe qu\'il a faitDéconnecter', 'claude-codeOmarpaiementsLire les APIaucuneCe qu\'il a faitDéconnecter']);

    fireEvent.click((await zone()).getByRole('button', { name: 'Ce que claude-code, agent de Karim, a fait' }));
    expect(await screen.findByRole('region', { name: 'Ce que claude-code, agent de Karim, a fait' })).toBeTruthy();
    fireEvent.click((await zone()).getByRole('button', { name: 'Déconnecter claude-code, agent de Karim' }));
    fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Déconnecter claude-code, agent de Karim' }));

    expect(await screen.findByText('claude-code est déconnecté.')).toBeTruthy();
    await waitFor(async () => expect((await zone()).getAllByRole('row')).toHaveLength(2));
    expect(disconnectAgent).toHaveBeenCalledExactlyOnceWith('k.Karim');
    expect(screen.queryByRole('region', { name: 'Ce que claude-code, agent de Karim, a fait' })).toBeNull();
  });

  it('AC-03: Nadia reads what the agent of Karim did (A6.11)', async () => {
    const agentHistory = vi.fn(async () => ({
      calls: [{ at: '2027-01-14T10:12:00', operation: 'POST /api/proposals', target: null, right: null, outcome: 'refused' as const }], page: { number: 1, size: 30, total: 1 }
    }));
    mount({ instanceAgents: async () => ({ agents: [agent('Karim', false)] }), agentHistory });
    fireEvent.click((await zone()).getByRole('button', { name: 'Ce que claude-code, agent de Karim, a fait' }));
    const history = await screen.findByRole('table', { name: 'Ce que claude-code, agent de Karim, a fait' });
    expect(within(history).getAllByRole('row')[1]!.textContent).toBe('2027-01-14 à 10:12Proposer des exemplesRien de précisAucunRefusé');
    expect(agentHistory).toHaveBeenCalledExactlyOnceWith('k.Karim', 1);
  });

  it('is offered to no one who does not administer the instance, and says that the agents cannot be read to who does', async () => {
    const refused = (reason: string) => vi.fn(async () => { throw new FoundryRefusal('sent', reason, []); });
    const notTheirs = refused('NotAnAdministrator');
    mount({ instanceAgents: notTheirs });
    await waitFor(() => expect(notTheirs).toHaveBeenCalled());
    await act(async () => undefined);
    expect(screen.queryByRole('region', { name: 'Agents connectés' })).toBeNull();
    cleanup();

    mount({ instanceAgents: refused('AgentConnectionsUnreadable') });
    expect((await zone()).getByRole('alert').textContent).toMatch(/^Foundry ne peut pas lire/);
    expect((await zone()).queryByRole('table')).toBeNull();
  });

  it('says that no agent is connected', async () => {
    mount({});
    expect((await zone()).getByText('Aucun agent n\'est connecté.')).toBeTruthy();
  });
});

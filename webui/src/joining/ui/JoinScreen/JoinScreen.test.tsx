import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type JoinableSpaces, type JoinStanding } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { JoinScreen } from './JoinScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const PAYMENTS = 'Équipe Paiements · paiements';
const spaces = (standing?: JoinStanding): JoinableSpaces => ({
  address: 'claire@acme.example',
  spaces: [{ space: 'checkout', displayName: null, request: null }, { space: 'paiements', displayName: 'Équipe Paiements', request: standing ? { id: 'r1', standing } : null }]
});

function mount(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, outside = true) {
  const onAnswered = vi.fn();
  const view = render(<JoinScreen api={fakeFoundryApi({ joinableSpaces: async () => spaces(), ...overrides })} labels={labels} outside={outside} onAnswered={onAnswered} />);
  return { ...view, onAnswered };
}

const lines = () => within(screen.getByRole('list', { name: 'Espaces' })).getAllByRole('listitem').map(line => line.textContent);

describe('« Rejoindre un espace »', () => {
  it('AC-01: a person of no space asks for one, and reads that the request waits', async () => {
    const askToJoin = vi.fn(async () => spaces('waiting'));
    mount({ askToJoin });
    expect(screen.getByRole('heading', { name: 'Vous n\'appartenez à aucun espace' })).toBeTruthy();
    fireEvent.click(await screen.findByRole('button', { name: `Demander à rejoindre ${PAYMENTS}` }));
    expect(await screen.findByText(`Demande envoyée pour ${PAYMENTS}`)).toBeTruthy();
    expect(askToJoin).toHaveBeenCalledExactlyOnceWith('paiements');
    expect(lines()).toEqual(['checkoutDemander à rejoindre', `${PAYMENTS}Demande en attenteRetirer la demande`]);
    expect(screen.getByText('Vos demandes portent votre adresse claire@acme.example.')).toBeTruthy();
  });

  it('AC-04: only offers to take back a request that waits', async () => {
    const withdrawJoinRequest = vi.fn(async () => spaces());
    mount({ joinableSpaces: async () => spaces('waiting'), withdrawJoinRequest });
    fireEvent.click(await screen.findByRole('button', { name: `Retirer la demande pour ${PAYMENTS}` }));
    expect(await screen.findByText(`Demande retirée pour ${PAYMENTS}`)).toBeTruthy();
    expect(withdrawJoinRequest).toHaveBeenCalledExactlyOnceWith('r1');
    expect(screen.queryByRole('button', { name: 'Voir si j\'ai une réponse' })).toBeNull();
  });

  it('AC-03: reads that a request was refused, and may ask again', async () => {
    mount({ joinableSpaces: async () => spaces('refused') }, false);
    expect(screen.getByRole('heading', { name: 'Rejoindre un espace' })).toBeTruthy();
    expect(await screen.findByRole('button', { name: `Refaire la demande pour ${PAYMENTS}` })).toBeTruthy();
    expect(lines()[1]).toBe(`${PAYMENTS}Demande refuséeRefaire la demande`);
  });

  it('reads that a request closed with its archived space, with nothing to do about it (A2.2)', async () => {
    mount({ joinableSpaces: async () => spaces('closed') });
    await screen.findByText('Demande close : espace archivé');
    expect(lines()).toEqual(['checkoutDemander à rejoindre', `${PAYMENTS}Demande close : espace archivé`]);
    expect(screen.queryByRole('button', { name: 'Voir si j\'ai une réponse' })).toBeNull();
  });

  it('example 6: says that the address is not verified, without any space', async () => {
    mount({ joinableSpaces: async () => ({ address: null, spaces: [] }) });
    expect(await screen.findByText('Votre adresse n\'est pas vérifiée, contactez un administrateur')).toBeTruthy();
    expect(screen.queryByRole('region', { name: 'Espaces' })).toBeNull();
  });

  it('asks on demand whether an answer came, and tells the page', async () => {
    let standing: JoinStanding = 'waiting';
    const { onAnswered } = mount({ joinableSpaces: async () => spaces(standing) });
    fireEvent.click(await screen.findByRole('button', { name: 'Voir si j\'ai une réponse' }));
    expect(await screen.findByText('Pas encore de réponse')).toBeTruthy();
    standing = 'refused';
    fireEvent.click(screen.getByRole('button', { name: 'Voir si j\'ai une réponse' }));
    expect(await screen.findByText('Vous avez reçu une réponse')).toBeTruthy();
    expect(screen.getByText('Demande refusée')).toBeTruthy();
    expect(onAnswered).toHaveBeenCalledTimes(2);
  });

  it('says that an answer came while another request still waits', async () => {
    let first: JoinStanding = 'waiting';
    const both = (): JoinableSpaces => ({
      address: 'claire@acme.example',
      spaces: [{ space: 'checkout', displayName: null, request: { id: 'r2', standing: 'waiting' } }, { space: 'paiements', displayName: 'Équipe Paiements', request: { id: 'r1', standing: first } }]
    });
    mount({ joinableSpaces: async () => both() });
    const check = await screen.findByRole('button', { name: 'Voir si j\'ai une réponse' });
    first = 'refused';
    fireEvent.click(check);
    expect(await screen.findByText('Vous avez reçu une réponse')).toBeTruthy();
    expect(screen.queryByText('Pas encore de réponse')).toBeNull();
    expect(lines()).toEqual(['checkoutDemande en attenteRetirer la demande', `${PAYMENTS}Demande refuséeRefaire la demande`]);
  });

  it('keeps the focus on the space acted on, or gives it to the list once its button is gone', async () => {
    let standing: JoinStanding = 'waiting';
    mount({ joinableSpaces: async () => spaces(standing), askToJoin: async () => spaces('waiting') });
    const check = await screen.findByRole('button', { name: 'Voir si j\'ai une réponse' });
    check.focus();
    standing = 'refused';
    fireEvent.click(check);
    const again = await screen.findByRole('button', { name: `Refaire la demande pour ${PAYMENTS}` });
    await waitFor(() => expect(document.activeElement).toBe(screen.getByRole('heading', { name: 'Espaces' })));
    again.focus();
    fireEvent.click(again);
    const withdraw = await screen.findByRole('button', { name: `Retirer la demande pour ${PAYMENTS}` });
    await waitFor(() => expect(document.activeElement).toBe(withdraw));
  });

  it('writes a refusal, reads the spaces again, and sends one thing at a time', async () => {
    let refuse: (why: Error) => void = () => undefined;
    const joinableSpaces = vi.fn(async () => spaces());
    mount({ joinableSpaces, askToJoin: () => new Promise((_, reject) => { refuse = reject; }) });
    fireEvent.click(await screen.findByRole('button', { name: `Demander à rejoindre ${PAYMENTS}` }));
    expect(screen.getByRole('button', { name: 'Demander à rejoindre checkout' })).toHaveProperty('disabled', true);
    joinableSpaces.mockResolvedValue(spaces('waiting'));
    await act(async () => refuse(new FoundryRefusal('sent', 'TooManyJoinRequests', ['10'])));
    expect(screen.getByRole('alert').textContent).toBe('Au plus 10 demandes par jour, celles retirées comprises : réessayez demain');
    await waitFor(() => expect(lines()[1]).toContain('Demande en attente'));
    expect(screen.getByRole('button', { name: 'Demander à rejoindre checkout' })).toHaveProperty('disabled', false);
  });

  it('says so when there is no other space, or when they cannot be read, and drops an answer that comes once left', async () => {
    mount({ joinableSpaces: async () => ({ address: 'claire@acme.example', spaces: [] }) }, false);
    expect(await screen.findByText('Il n\'y a aucun autre espace à rejoindre')).toBeTruthy();
    cleanup();
    let answer: (read: JoinableSpaces) => void = () => undefined;
    mount({ joinableSpaces: () => new Promise(done => { answer = done; }) }).unmount();
    await act(async () => answer(spaces()));
    mount({ joinableSpaces: async () => { throw new FoundryRefusal('sent', 'JoinRequestsUnreadable', []); } });
    expect((await screen.findByRole('alert')).textContent).toMatch(/^Foundry ne peut pas lire les demandes/);
  });
});

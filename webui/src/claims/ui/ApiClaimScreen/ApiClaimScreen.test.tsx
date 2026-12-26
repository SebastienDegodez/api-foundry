import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiClaimStanding, type LastApiClaim } from '../../../shared/kernel/foundry';
import type { ClaimsGateway } from '../../application/ClaimsGateway';
import { ApiClaimScreen } from './ApiClaimScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.claim.title': 'Revendication', 'ui.claim.intro': '{0} demande à la posséder', 'ui.claim.action': 'Revendiquer', 'ui.claim.waiting': 'Revendication déjà en cours',
  'ui.claim.waiting.by': 'Demandée par {0} le {1}', 'ui.claim.withdraw': 'Retirer la revendication', 'ui.claim.refused': 'Refusée par {0}', 'ui.claim.validated': 'Validée par {0}',
  'ui.claim.closed.yours': 'Close, {0} vous appartient', 'ui.claim.closed.elsewhere': 'Close, {0} appartient à une autre équipe', 'ui.claim.notYou': 'Un Contributeur de {0} la revendique',
  'ui.claim.said.withdrawn': 'Revendication retirée', 'ui.refusal.ClaimedApiOwned': 'Elle appartient déjà à une équipe', 'ui.refusal.ApiClaimAlreadyWaiting': 'Une revendication attend déjà', 'ui.refusal.ApiClaimsUnreadable': 'Les revendications ne se lisent plus'
};
const last = (outcome: LastApiClaim['outcome'], person = 'Claire'): LastApiClaim => ({ id: 'c1', outcome, person, at: '2027-01-12T12:00:00Z' });
const nothing: ApiClaimStanding = { claimable: false, withdrawable: false, claim: null };
const free: ApiClaimStanding = { ...nothing, claimable: true };
const waiting: ApiClaimStanding = { ...nothing, withdrawable: true, claim: last('waiting') };

const gateway = (read: ApiClaimStanding, overrides: Partial<Omit<ClaimsGateway, 'apiClaim'>> = {}) => ({
  apiClaim: vi.fn(async (_api: string) => read), claimApi: vi.fn(async () => waiting), withdrawApiClaim: vi.fn(async () => free), ...overrides
});
const unreadable = () => {
  const api = gateway(nothing);
  api.apiClaim.mockRejectedValue(new FoundryRefusal('x', 'ApiClaimsUnreadable'));
  return api;
};
const page = (api: ClaimsGateway, ownerless = true, name = 'api-stock') => <ApiClaimScreen api={api} name={name} ownerless={ownerless} labels={labels} teamSpace="paiements" />;
const mount = async (api: ClaimsGateway, ownerless = true) => {
  const view = render(page(api, ownerless));
  await act(async () => undefined);
  return view;
};
const zone = () => within(screen.getByRole('region', { name: 'Revendication' }));
const texts = () => zone().getAllByRole('paragraph').map(line => line.textContent);
const press = (name: string) => act(async () => fireEvent.click(zone().getByRole('button', { name })));

afterEach(cleanup);

describe('the claim of an API by a team space', () => {
  it('AC-01: Claire claims an API without owner, then reads that the claim waits, on the button that takes it back', async () => {
    const api = gateway(free);
    await mount(api);
    expect(texts()).toEqual(['paiements demande à la posséder']);
    await press('Revendiquer');
    expect(api.claimApi).toHaveBeenCalledWith('api-stock');
    expect(texts()).toEqual(['Revendication déjà en coursDemandée par Claire le 2027-01-12']);
    const takeBack = zone().getByRole('button', { name: 'Retirer la revendication', description: /Revendication déjà en cours ?Demandée par Claire le 2027-01-12/ });
    expect(document.activeElement).toBe(takeBack);
    expect(zone().getByRole('status').textContent).toBe('');
  });

  it('AC-05: Paul, of the same space, only takes back the claim that waits, and may claim again', async () => {
    const api = gateway(waiting);
    await mount(api);
    expect(zone().getAllByRole('button').map(button => button.textContent)).toEqual(['Retirer la revendication']);
    await press('Retirer la revendication');
    expect(api.withdrawApiClaim).toHaveBeenCalledWith('c1', 'api-stock');
    expect(zone().getByRole('status').textContent).toBe('Revendication retirée');
    expect(document.activeElement).toBe(zone().getByRole('button', { name: 'Revendiquer' }));
  });

  it('AC-03: reads who refused, with the button that claims again under it', async () => {
    await mount(gateway({ ...free, claim: last('refused', 'Nadia') }));
    expect(texts()).toEqual(['Refusée par Nadia', 'paiements demande à la posséder']);
    expect(zone().getByRole('button', { name: 'Revendiquer' })).toBeTruthy();
  });

  it.each([
    [last('validated', 'Nadia'), 'Validée par Nadia'],
    [last('closedAsYours'), 'Close, api-stock vous appartient'],
    [last('closedElsewhere'), 'Close, api-stock appartient à une autre équipe']
  ])('AC-02, AC-04: tells on the page of an API with an owner how the claim ended, with nothing to do', async (claim, text) => {
    await mount(gateway({ ...nothing, claim }), false);
    expect(texts()).toEqual([text]);
    expect(zone().queryByRole('button')).toBeNull();
  });

  it('shows nothing of an API with an owner that the space never claimed, or whose claim cannot be read', async () => {
    const view = await mount(gateway(nothing), false);
    expect(view.container.innerHTML).toBe('');
    view.unmount();
    const failing = await mount(unreadable(), false);
    expect(failing.container.innerHTML).toBe('');
  });

  it('says who may claim to someone who may not, and tells them only that a claim waits when one does', async () => {
    const view = await mount(gateway(nothing));
    expect(texts()).toEqual(['Un Contributeur de paiements la revendique']);
    expect(zone().queryByRole('button')).toBeNull();
    view.unmount();
    await mount(gateway({ ...waiting, withdrawable: false }));
    expect(texts()).toEqual(['Revendication déjà en coursDemandée par Claire le 2027-01-12']);
    expect(zone().queryByRole('button')).toBeNull();
  });

  it('does not tell Claire that she may not claim when the API received an owner meanwhile', async () => {
    const api = gateway(free, { claimApi: vi.fn(async () => { throw new FoundryRefusal('x', 'ClaimedApiOwned'); }) });
    await mount(api);
    api.apiClaim.mockResolvedValueOnce(nothing);
    await press('Revendiquer');
    expect(zone().queryByRole('paragraph')).toBeNull();
    expect(zone().getByRole('alert').textContent).toBe('Elle appartient déjà à une équipe');
    expect(document.activeElement).toBe(zone().getByRole('heading', { name: 'Revendication' }));
  });

  it.each([
    [last('validated', 'Nadia'), 'Validée par Nadia'],
    [last('closedAsYours'), 'Close, api-stock vous appartient'],
    [last('closedElsewhere'), 'Close, api-stock appartient à une autre équipe']
  ])('tells how the claim ended, not who may claim, on a page read before the API received its owner', async (claim, text) => {
    await mount(gateway({ ...nothing, claim }));
    expect(texts()).toEqual([text]);
  });

  it('says who may claim to a reader, under a claim that was refused', async () => {
    await mount(gateway({ ...nothing, claim: last('refused', 'Nadia') }));
    expect(texts()).toEqual(['Refusée par Nadia', 'Un Contributeur de paiements la revendique']);
  });

  it('says why the claims of an API without owner cannot be read', async () => {
    await mount(unreadable());
    expect(zone().getByRole('alert').textContent).toBe('Les revendications ne se lisent plus');
    expect(zone().queryByRole('button')).toBeNull();
  });

  it('reads the claim again when a colleague was faster, and keeps what it showed when it cannot', async () => {
    const api = gateway(free, { claimApi: vi.fn(async () => { throw new FoundryRefusal('x', 'ApiClaimAlreadyWaiting'); }) });
    await mount(api);
    api.apiClaim.mockResolvedValueOnce(waiting);
    await press('Revendiquer');
    expect(zone().getByRole('alert').textContent).toBe('Une revendication attend déjà');
    expect(zone().getByRole('button', { name: 'Retirer la revendication' })).toBe(document.activeElement);
    cleanup();

    const alone = gateway(free, { claimApi: api.claimApi });
    await mount(alone);
    alone.apiClaim.mockRejectedValueOnce(new Error('offline'));
    await press('Revendiquer');
    expect(zone().getByRole('alert').textContent).toBe('Une revendication attend déjà');
    expect(zone().getByRole<HTMLButtonElement>('button', { name: 'Revendiquer' }).disabled).toBe(false);
  });

  it('sends one thing at a time', async () => {
    let answer: (standing: ApiClaimStanding) => void = () => undefined;
    await mount(gateway(free, { claimApi: () => new Promise(resolve => { answer = resolve; }) }));
    await press('Revendiquer');
    expect(zone().getByRole<HTMLButtonElement>('button', { name: 'Revendiquer' }).disabled).toBe(true);
    await act(async () => answer(waiting));
    expect(zone().getByRole<HTMLButtonElement>('button', { name: 'Retirer la revendication' }).disabled).toBe(false);
  });

  it('drops the answers about an API whose page is left', async () => {
    let answer: (standing: ApiClaimStanding) => void = () => undefined;
    let read: (standing: ApiClaimStanding) => void = () => undefined;
    const api = gateway(free, { claimApi: () => new Promise(resolve => { answer = resolve; }) });
    const view = await mount(api);
    await press('Revendiquer');
    api.apiClaim.mockReturnValueOnce(new Promise(resolve => { read = resolve; }));
    view.rerender(page(api, true, 'api-devis'));
    await act(async () => answer(waiting));
    expect(view.container.innerHTML).toBe('');
    view.rerender(page(gateway({ ...free, claim: last('refused', 'Nadia') }), true, 'api-facture'));
    await act(async () => read(waiting));
    expect(texts()[0]).toBe('Refusée par Nadia');
  });
});

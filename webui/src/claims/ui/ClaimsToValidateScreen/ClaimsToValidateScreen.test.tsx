import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type OtherTeamClaim, type OtherTeamClaims } from '../../../shared/kernel/foundry';
import type { ClaimsToValidateGateway } from '../../application/ClaimsToValidateGateway';
import { ClaimsToValidateScreen } from './ClaimsToValidateScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.toValidate.title': 'À valider', 'ui.toValidate.intro': 'Ces équipes revendiquent une API', 'ui.toValidate.asked': '{0} · demandée le {1}',
  'ui.admin.claims.validate': 'Valider', 'ui.admin.claims.validateFor': 'Valider {0} pour {1}', 'ui.admin.apis.said.assigned': '{0} appartient à {1}',
  'ui.refusal.MemberOfClaimingTeam': 'Vous êtes membre de l\'équipe qui revendique', 'ui.refusal.SeveralTeamsClaim': 'Plusieurs équipes la revendiquent, un administrateur tranche',
  'ui.refusal.ClaimMadeByThemselves': 'Vous avez fait cette revendication', 'ui.refusal.ClaimKeptForAdministrator': 'Un administrateur tranche',
  'ui.refusal.ApiClaimNotWaiting': 'Elle n\'attend plus de réponse', 'ui.refusal.OtherTeamValidationDisabled': 'Seul un administrateur valide'
};
const stock: OtherTeamClaim = { id: 'c1', api: 'api-stock', space: 'paiements', at: '2027-01-12T12:00:00Z', obstacle: null };
const devis: OtherTeamClaim = { id: 'c2', api: 'api-devis', space: 'livraison', at: 'one day', obstacle: null };

const gateway = (claims: OtherTeamClaim[], validate: ClaimsToValidateGateway['validateOtherTeamClaim'] = async () => ({ claims: claims.slice(1) })) =>
  ({ otherTeamClaims: vi.fn(async (): Promise<OtherTeamClaims> => ({ claims })), validateOtherTeamClaim: vi.fn(validate) });
const refusing = (reason: string) => async () => { throw new FoundryRefusal('x', reason); };
const mount = async (api: ClaimsToValidateGateway, onValidated = vi.fn()) => {
  const view = render(<ClaimsToValidateScreen api={api} labels={labels} onValidated={onValidated} />);
  await act(async () => undefined);
  return view;
};
const zone = () => within(screen.getByRole('region', { name: 'À valider' }));
const items = () => zone().queryAllByRole('listitem').map(item => item.textContent);
const press = (name: string) => act(async () => fireEvent.click(zone().getByRole('button', { name })));
const title = () => zone().getByRole('heading', { name: 'À valider' });

afterEach(cleanup);

describe('the claims of the other teams, to validate', () => {
  it('AC-01: Léa reads the API, the team and the date, validates, and the catalogue is told', async () => {
    const api = gateway([stock, devis]);
    const onValidated = vi.fn();
    await mount(api, onValidated);
    expect(items()).toEqual(['api-stock paiements · demandée le 2027-01-12Valider', 'api-devis livraison · demandée le one dayValider']);
    await press('Valider api-stock pour paiements');
    expect(api.validateOtherTeamClaim).toHaveBeenCalledWith('c1');
    expect(items()).toEqual(['api-devis livraison · demandée le one dayValider']);
    expect(zone().getByRole('status').textContent).toBe('api-stock appartient à paiements');
    expect(document.activeElement).toBe(title());
    expect(onValidated).toHaveBeenCalledOnce();
  });

  it('says what the last validation did once no claim is left', async () => {
    await mount(gateway([stock]));
    await press('Valider api-stock pour paiements');
    expect(zone().queryByRole('list')).toBeNull();
    expect(zone().queryByText('Ces équipes revendiquent une API')).toBeNull();
    expect(zone().getByRole('status').textContent).toBe('api-stock appartient à paiements');
  });

  it.each([
    ['AC-02', 'MemberOfClaimingTeam', 'Vous êtes membre de l\'équipe qui revendique'],
    ['who claimed', 'ClaimMadeByThemselves', 'Vous avez fait cette revendication'],
    ['readers outside the company', 'ClaimKeptForAdministrator', 'Un administrateur tranche'],
    ['AC-03', 'SeveralTeamsClaim', 'Plusieurs équipes la revendiquent, un administrateur tranche']
  ] as const)('%s: reads why in place of the button', async (_, obstacle, text) => {
    await mount(gateway([{ ...stock, obstacle }]));
    expect(items()).toEqual([`api-stock paiements · demandée le 2027-01-12${text}`]);
    expect(zone().queryByRole('button')).toBeNull();
  });

  it('AC-04: shows nothing while no claim is listed, nor when they cannot be read', async () => {
    const view = await mount(gateway([]));
    expect(view.container.innerHTML).toBe('');
    view.unmount();
    const failing = await mount({ ...gateway([stock]), otherTeamClaims: refusing('OtherTeamValidationUnreadable') });
    expect(failing.container.innerHTML).toBe('');
  });

  it('says why a validation was refused, over the claims as they now are, and does not tell the catalogue', async () => {
    const api = gateway([stock], refusing('OtherTeamValidationDisabled'));
    const onValidated = vi.fn();
    await mount(api, onValidated);
    api.otherTeamClaims.mockResolvedValueOnce({ claims: [] });
    await press('Valider api-stock pour paiements');
    expect(items()).toEqual([]);
    expect(zone().getByRole('alert').textContent).toBe('Seul un administrateur valide');
    expect(zone().getByRole('status').textContent).toBe('');
    expect(document.activeElement).toBe(title());
    expect(onValidated).not.toHaveBeenCalled();
  });

  it('keeps the claims it showed when they cannot be read again after a refusal', async () => {
    const api = gateway([stock], refusing('ApiClaimNotWaiting'));
    await mount(api);
    api.otherTeamClaims.mockRejectedValueOnce(new Error('offline'));
    await press('Valider api-stock pour paiements');
    expect(zone().getByRole('alert').textContent).toBe('Elle n\'attend plus de réponse');
    expect(zone().getByRole<HTMLButtonElement>('button', { name: 'Valider api-stock pour paiements' }).disabled).toBe(false);
  });

  it('sends one validation at a time, and drops the answers once the page is left or another Foundry answers', async () => {
    let answer: (left: OtherTeamClaims) => void = () => undefined;
    let read: (claims: OtherTeamClaims) => void = () => undefined;
    const api = gateway([stock, devis], () => new Promise(resolve => { answer = resolve; }));
    const view = await mount(api);
    await press('Valider api-stock pour paiements');
    expect(zone().getAllByRole<HTMLButtonElement>('button').map(button => button.disabled)).toEqual([true, true]);
    const slow = { ...gateway([]), otherTeamClaims: () => new Promise<OtherTeamClaims>(resolve => { read = resolve; }) };
    view.rerender(<ClaimsToValidateScreen api={slow} labels={labels} onValidated={vi.fn()} />);
    await act(async () => answer({ claims: [] }));
    expect(items()).toHaveLength(2);
    view.rerender(<ClaimsToValidateScreen api={gateway([devis])} labels={labels} onValidated={vi.fn()} />);
    await act(async () => read({ claims: [] }));
    expect(items()).toHaveLength(1);
  });
});

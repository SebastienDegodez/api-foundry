import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiAssignments, type WaitingApiClaim } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { AdminScreen } from '../AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.claims.title': 'Revendications', 'ui.admin.claims.none': 'Aucune revendication', 'ui.admin.claims.what': '{0} · {1}', 'ui.admin.claims.asked': 'demandée par {0} le {1}',
  'ui.admin.claims.validate': 'Valider', 'ui.admin.claims.validateFor': 'Valider {0} pour {1}', 'ui.admin.claims.refuse': 'Refuser', 'ui.admin.claims.refuseFor': 'Refuser {0} à {1}',
  'ui.admin.claims.confirm': 'Valider quand même', 'ui.admin.claims.confirm.consequence': '{0} appartiendra à {1} seul, vue des partenaires', 'ui.admin.claims.said.refused': 'Revendication de {0} par {1} refusée',
  'ui.admin.apis.said.assigned': '{0} appartient à {1}', 'ui.admin.apis.confirm.closed': 'Plus aucun partenaire', 'ui.admin.apis.confirm.assign.consequence': '{0} sera à {1}', 'ui.admin.spaces.cancel': 'Annuler',
  'ui.admin.apis.title': 'Affectation des API', 'ui.admin.apis.ownerless': 'API sans propriétaire', 'ui.admin.apis.form.title': 'Affecter ou transférer une API', 'ui.admin.apis.field.api': 'API',
  'ui.admin.apis.field.space': 'Espace', 'ui.admin.apis.assign': 'Affecter', 'ui.admin.apis.option': '{0} · {1}',
  'ui.admin.spaces.repositories': 'Dépôts', 'ui.admin.spaces.repositories.repository': 'Dépôt', 'ui.admin.spaces.repositories.attach': 'Rattacher',
  'ui.pipelines.line': '{0} · {1} · {2}',
  'ui.refusal.ApiOpenToPartners': 'Ouverte à {0} : cet accès suit l\'API', 'ui.refusal.ApiClaimNotWaiting': 'Elle n\'attend plus de réponse', 'ui.refusal.ApiClaimsUnreadable': 'Les revendications ne se lisent plus'
};
const LUMEN = { company: 'lumen-bank', name: 'Lumen Bank' };
const NORDIA = { company: 'nordia', name: 'Nordia' };
const stock: WaitingApiClaim = { id: 'c1', api: 'api-stock', space: 'paiements', person: 'Claire', at: '2027-01-12T12:00:00Z', partners: [] };
const devis: WaitingApiClaim = { id: 'c2', api: 'api-devis', space: 'ghost', person: 'Paul', at: 'one day', partners: [LUMEN, NORDIA] };

// Foundry as far as the zone goes: the claims that wait, each leaving once answered, and an API without owner to assign directly.
function foundry(...claims: WaitingApiClaim[]) {
  let kept = claims;
  const answered = (id: string) => {
    kept = kept.filter(claim => claim.id !== id);
    return { claims: kept };
  };
  const assignments: ApiAssignments = { apis: [{ api: 'api-stock', version: '1.4.0', teams: [], ownerless: true, assignedTo: null, lostOnceWithdrawn: false, partners: [] }], decisions: [] };
  return {
    teamSpaces: async () => ({ spaces: ['paiements'], manageable: true, names: [{ space: 'paiements', name: 'Équipe Paiements' }], decisions: [] }),
    apiAssignments: vi.fn(async () => assignments),
    apiClaims: vi.fn(async () => ({ claims: kept })),
    validateApiClaim: vi.fn(async (id: string, _confirmed: string[]) => answered(id)),
    refuseApiClaim: vi.fn(async (id: string) => answered(id)),
    now: (...left: WaitingApiClaim[]) => { kept = left; }
  };
}

// Who may validate has its own tests, OtherTeamValidation.test.tsx: here it is still being read, and the zone holds the claims alone.
const neverRead = () => new Promise<never>(() => undefined);
const mount = async (overrides: Parameters<typeof fakeFoundryApi>[0]) => {
  const view = render(<AdminScreen api={fakeFoundryApi({ otherTeamValidation: neverRead, ...overrides })} saveFile={vi.fn()} labels={labels} onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />);
  await screen.findByRole('region', { name: 'Revendications' });
  await act(async () => undefined);
  return view;
};
const zone = () => within(screen.getByRole('region', { name: 'Revendications' }));
const items = () => zone().queryAllByRole('listitem').map(item => item.querySelector('span')?.textContent);
const press = (name: string) => act(async () => fireEvent.click(zone().getByRole('button', { name })));
const title = () => zone().getByRole('heading', { name: 'Revendications' });
const said = () => zone().getByRole('status').textContent;
const refuse = (reason: string) => { throw new FoundryRefusal('refused', reason, ['Nordia']); };

afterEach(cleanup);

describe('the claims on the APIs in the Administration (A4.5)', () => {
  it('AC-01, AC-02: Nadia reads who asks for what, and validates it at once when no partner reads the API', async () => {
    const api = foundry(stock, devis);
    await mount(api);
    expect(items()).toEqual(['api-stock · Équipe Paiements · paiements · demandée par Claire le 2027-01-12', 'api-devis · ghost · demandée par Paul le one day']);
    expect(api.apiAssignments).toHaveBeenCalledTimes(1);
    await press('Valider api-stock pour Équipe Paiements · paiements');
    expect(api.validateApiClaim).toHaveBeenCalledWith('c1', []);
    expect(items()).toEqual(['api-devis · ghost · demandée par Paul le one day']);
    expect(said()).toBe('api-stock appartient à Équipe Paiements · paiements');
    expect(document.activeElement).toBe(title());
    expect(api.apiAssignments).toHaveBeenCalledTimes(2);
  });

  it('AC-03: refuses a claim, and says when none is left', async () => {
    const api = foundry(stock);
    await mount(api);
    expect(zone().queryByText('Aucune revendication')).toBeNull();
    await press('Refuser api-stock à Équipe Paiements · paiements');
    expect(api.refuseApiClaim).toHaveBeenCalledWith('c1');
    expect(said()).toBe('Revendication de api-stock par Équipe Paiements · paiements refusée');
    expect(zone().getByText('Aucune revendication')).toBeTruthy();
    expect(zone().queryByRole('list')).toBeNull();
    expect(api.apiAssignments).toHaveBeenCalledTimes(1);
  });

  it('names the partners who will read the API again, and gives it once Nadia confirms', async () => {
    const api = foundry(devis);
    await mount(api);
    await press('Valider api-devis pour ghost');
    const confirmation = zone().getByRole('group', { name: 'Ouverte à Lumen Bank, Nordia : cet accès suit l\'API', description: 'api-devis appartiendra à ghost seul, vue des partenaires' });
    expect(document.activeElement).toBe(confirmation);
    await press('Annuler');
    expect(zone().queryByRole('group')).toBeNull();
    expect(document.activeElement).toBe(zone().getByRole('button', { name: 'Valider api-devis pour ghost' }));
    expect(api.validateApiClaim).not.toHaveBeenCalled();
    await press('Valider api-devis pour ghost');
    await press('Valider quand même');
    expect(api.validateApiClaim).toHaveBeenCalledWith('c2', ['lumen-bank', 'nordia']);
    expect(zone().queryByRole('group')).toBeNull();
  });

  it('asks again when a partner came meanwhile, or says that none is left', async () => {
    const api = foundry(stock);
    await mount(api);
    api.validateApiClaim.mockImplementationOnce(async () => refuse('ApiOpenToPartners'));
    api.now({ ...stock, partners: [NORDIA] });
    await press('Valider api-stock pour Équipe Paiements · paiements');
    expect(document.activeElement).toBe(zone().getByRole('group', { name: 'Ouverte à Nordia : cet accès suit l\'API' }));
    expect(zone().queryByRole('alert')).toBeNull();
    api.validateApiClaim.mockImplementationOnce(async () => refuse('ApiOpenToPartners'));
    api.now(stock);
    await press('Valider quand même');
    expect(zone().getByRole('group', { name: 'Plus aucun partenaire', description: 'api-stock sera à Équipe Paiements · paiements' })).toBeTruthy();
  });

  it('reads the claims again when one no longer waits, and says so', async () => {
    const api = foundry(stock);
    await mount(api);
    api.refuseApiClaim.mockImplementationOnce(async () => refuse('ApiClaimNotWaiting'));
    api.now(devis);
    await press('Refuser api-stock à Équipe Paiements · paiements');
    expect(zone().getByRole('alert').textContent).toBe('Elle n\'attend plus de réponse');
    expect(items()).toEqual(['api-devis · ghost · demandée par Paul le one day']);
    expect(document.activeElement).toBe(title());
    api.validateApiClaim.mockImplementationOnce(async () => refuse('ApiOpenToPartners'));
    await press('Valider api-devis pour ghost');
    api.now();
    await press('Valider quand même');
    expect(zone().getByRole('alert').textContent).toBe('Ouverte à Nordia : cet accès suit l\'API');
  });

  it('says why the claims cannot be read, then shows them once another zone made it read them again', async () => {
    const api = foundry(stock);
    api.apiClaims.mockImplementationOnce(async () => refuse('ApiClaimsUnreadable'));
    await mount(api);
    expect(zone().getByRole('alert').textContent).toBe('Les revendications ne se lisent plus');
    expect(zone().queryByText('Aucune revendication')).toBeNull();
    api.now();
    const assignments = within(screen.getByRole('region', { name: 'Affectation des API' }));
    fireEvent.change(assignments.getByRole('combobox', { name: 'API' }), { target: { value: 'api-stock' } });
    fireEvent.change(assignments.getByRole('combobox', { name: 'Espace' }), { target: { value: 'paiements' } });
    await act(async () => fireEvent.click(within(assignments.getByRole('form', { name: 'Affecter ou transférer une API' })).getByRole('button', { name: 'Affecter' })));
    expect(zone().queryByRole('alert')).toBeNull();
    expect(zone().getByText('Aucune revendication')).toBeTruthy();
  });

  it('reads the claims again once a repository is attached to a space', async () => {
    const api = foundry(stock);
    await mount(api);
    await act(async () => fireEvent.click(screen.getByRole('button', { name: /^Dépôts/ })));
    api.now();
    fireEvent.change(screen.getByRole('textbox', { name: 'Dépôt' }), { target: { value: 'acme/stock-api' } });
    await act(async () => fireEvent.click(screen.getByRole('button', { name: 'Rattacher' })));
    expect(zone().getByText('Aucune revendication')).toBeTruthy();
    expect(api.apiAssignments).toHaveBeenCalledTimes(2);
  });

  it('answers one claim at a time, and drops the answer that comes once the screen is left', async () => {
    let answer: (left: { claims: WaitingApiClaim[] }) => void = () => undefined;
    const api = foundry(stock, devis);
    api.refuseApiClaim.mockImplementationOnce(() => new Promise(resolve => { answer = resolve; }));
    const view = await mount(api);
    await press('Refuser api-stock à Équipe Paiements · paiements');
    expect(zone().getAllByRole<HTMLButtonElement>('button').every(button => button.disabled)).toBe(true);
    view.unmount();
    await act(async () => answer({ claims: [] }));
    expect(screen.queryByRole('region', { name: 'Revendications' })).toBeNull();
  });

  it('shows nothing to a person who does not administer the instance', async () => {
    const api = foundry(stock);
    render(<AdminScreen api={fakeFoundryApi({ ...api, teamSpaces: async () => ({ spaces: ['paiements'], manageable: false, names: [], decisions: [] }) })} saveFile={vi.fn()} labels={labels}
      onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />);
    await act(async () => undefined);
    expect(screen.queryByRole('region', { name: 'Revendications' })).toBeNull();
    expect(api.apiClaims).not.toHaveBeenCalled();
  });

  it('reads the trusted pipelines again once an API is given to a space: those of the former one are suspended, not the one of the SDK on Azure DevOps (EP-007)', async () => {
    const docs = { api: 'api-stock', forge: 'GitHub', repository: 'acme/docs', person: 'Inès', at: '2027-01-02T09:00:00Z', sdk: false };
    const sdk = { ...docs, forge: 'Azure DevOps', repository: 'contoso/payments/api-stock-sdk', sdk: true, suspended: false };
    let suspended = false;
    const trustedPipelines = vi.fn(async () => ({ readable: true, manageable: true, pipelines: [{ ...docs, suspended }, sdk], decisions: [] }));
    await mount({ ...foundry(stock), trustedPipelines });
    expect(screen.queryByText('ui.pipelines.suspended')).toBeNull();
    suspended = true;
    await press('Valider api-stock pour Équipe Paiements · paiements');
    expect(screen.getByText('ui.pipelines.suspended')).toBeTruthy();
    expect(screen.getByText(/Azure DevOps · contoso\/payments\/api-stock-sdk · api-stock/)).toBeTruthy();
    expect(trustedPipelines).toHaveBeenCalledTimes(2);
  });

  it('leaves a pipeline being added its own reading of the list', async () => {
    let added: () => void = () => undefined;
    const list = { readable: true, manageable: true, pipelines: [], decisions: [] };
    const trustedPipelines = vi.fn(async () => list);
    await mount({
      ...foundry(stock), trustedPipelines, authorisePipeline: () => new Promise(resolve => { added = () => resolve(list); }),
      sdkRepositories: async () => ({ repositories: [] }),
      catalogue: async () => ({
        apis: [{ name: 'api-stock', version: '1.4.0', protocol: 'REST', owner: { kind: 'team' as const, teams: ['paiements'] } }], verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'], recentChanges: []
      })
    });
    const pipelines = within(screen.getByRole('region', { name: 'ui.pipelines.title' }));
    fireEvent.change(pipelines.getByRole('textbox'), { target: { value: 'acme/docs' } });
    await act(async () => fireEvent.click(pipelines.getByRole('button', { name: 'ui.pipelines.add' })));
    await press('Valider api-stock pour Équipe Paiements · paiements');
    expect(trustedPipelines).toHaveBeenCalledTimes(1);
    await act(async () => added());
    expect(trustedPipelines).toHaveBeenCalledTimes(2);
    expect(pipelines.getByRole<HTMLInputElement>('textbox').value).toBe('');
  });
});

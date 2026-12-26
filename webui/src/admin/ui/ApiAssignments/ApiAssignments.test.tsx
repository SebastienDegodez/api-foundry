import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiAssignments, type AssignableApi } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { AdminScreen } from '../AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.spaces.cancel': 'Annuler', 'ui.admin.spaces.journal.trace': '{0}, {1}', 'ui.admin.spaces.repositories': 'Dépôts', 'ui.admin.spaces.repositories.repository': 'Dépôt',
  'ui.admin.spaces.repositories.attach': 'Rattacher',
  'ui.admin.apis.title': 'Affectation des API', 'ui.admin.apis.ownerless': 'API sans propriétaire', 'ui.admin.apis.ownerless.none': 'Aucune API sans propriétaire',
  'ui.admin.apis.ownerless.hint': 'Tout espace peut les changer', 'ui.admin.apis.owner.none': 'sans propriétaire', 'ui.admin.apis.owner.unknown': 'propriétaire inconnu',
  'ui.admin.apis.option': '{0} · {1}', 'ui.admin.apis.assigned': 'API affectées', 'ui.admin.apis.gone': 'absente du catalogue', 'ui.admin.apis.assign': 'Affecter',
  'ui.admin.apis.transfer': 'Transférer', 'ui.admin.apis.withdraw': 'Retirer l\'affectation', 'ui.admin.apis.form.title': 'Affecter ou transférer une API',
  'ui.admin.apis.field.api': 'API', 'ui.admin.apis.field.space': 'Espace', 'ui.admin.apis.field.choose': 'Choisir',
  'ui.admin.apis.confirm.assign': 'Affecter quand même', 'ui.admin.apis.confirm.transfer': 'Transférer quand même',
  'ui.admin.apis.form.rights': 'Droits retirés', 'ui.admin.apis.form.follows': 'Partenaires suivis', 'ui.admin.apis.form.repository': 'Dépôt non suivi', 'ui.admin.apis.form.private': 'Privée, un rôle pour la revoir', 'ui.admin.apis.confirm.assign.consequence': '{0} appartiendra à {1}',
  'ui.admin.apis.confirm.withdraw': 'Retirer quand même', 'ui.admin.apis.confirm.withdraw.consequence': '{0} ne sera plus affectée à {1}',
  'ui.admin.apis.confirm.withdraw.lost': '{0} n\'y aura plus accès', 'ui.admin.apis.confirm.withdraw.ownerless': '{0} n\'est plus à {1}, ni à personne',
  'ui.admin.apis.confirm.closed': 'Plus aucun partenaire', 'ui.admin.apis.said.assigned': '{0} appartient à {1}', 'ui.admin.apis.said.private': '{0} appartient à {1}, privée',
  'ui.admin.apis.said.back': '{0} revient à {1}', 'ui.admin.apis.said.ownerless': '{0} est sans propriétaire', 'ui.admin.apis.said.withdrawn': '{0} n\'est plus affectée',
  'ui.admin.apis.journal': 'Journal des affectations', 'ui.admin.apis.journal.assigned': '{0} affectée à {1}', 'ui.admin.apis.journal.withdrawn': '{0} retirée de {1}',
  'ui.refusal.ApiOpenToPartners': 'Ouverte à {0} : cet accès suit l\'API', 'ui.refusal.ApiAlreadyAssigned': 'Déjà affectée à cet espace',
  'ui.refusal.ApiAssignmentsUnreadable': 'Le journal des affectations ne se lit plus', 'ui.refusal.ApiNotAssigned': 'Affectée à aucun espace',
  'ui.refusal.AssignedApiUnknown': 'Aucune API {0} à affecter'
};
const LUMEN = { company: 'lumen-bank', name: 'Lumen Bank' };
const NORDIA = { company: 'nordia', name: 'Nordia' };

const paiement: AssignableApi = { api: 'api-paiement', version: '1.0.0', teams: [], ownerless: true, assignedTo: null, ownerlessOnceWithdrawn: false, partners: [] };
const facture: AssignableApi = { api: 'api-facture', version: '2.0.0', teams: ['checkout'], ownerless: false, assignedTo: null, ownerlessOnceWithdrawn: false, partners: [] };
const given = (one: AssignableApi, space: string): AssignableApi => ({ ...one, teams: [space], ownerless: false, assignedTo: space });

// Foundry as far as the zone goes: the APIs it answers after each decision of Nadia, on 2026-12-25; « home » tells the owners by repository.
function foundry(held: AssignableApi[] = [paiement, facture], home: Record<string, string> = { 'api-facture': 'checkout' }) {
  let kept: ApiAssignments = { apis: held, decisions: [] };
  const decide = (api: string, space: string, assigned: boolean) => {
    const changed = (one: AssignableApi) => {
      const back = home[api];
      return assigned ? given(one, space) : { ...one, teams: back ? [back] : [], ownerless: !back, assignedTo: null };
    };
    kept = { apis: kept.apis.map(one => (one.api === api ? changed(one) : one)), decisions: [{ person: 'Nadia', at: '2026-12-25T10:00:00Z', api, space, assigned }, ...kept.decisions] };
    return kept;
  };
  return {
    teamSpaces: async () => ({ spaces: ['checkout', 'paiements'], manageable: true, names: [{ space: 'paiements', name: 'Équipe Paiements' }], decisions: [] }),
    apiAssignments: vi.fn(async () => kept),
    assignApi: vi.fn(async (api: string, space: string, _confirmed: string[]) => decide(api, space, true)),
    withdrawApiAssignment: vi.fn(async (api: string, _confirmed: string[]) => decide(api, kept.apis.find(one => one.api === api)?.assignedTo ?? '', false)),
    opens: (api: string, ...partners: AssignableApi['partners']) => {
      kept = { ...kept, apis: kept.apis.map(one => (one.api === api ? { ...one, partners } : one)) };
    }
  };
}

const mount = async (overrides: Parameters<typeof fakeFoundryApi>[0]) => {
  render(<AdminScreen api={fakeFoundryApi(overrides)} saveFile={vi.fn()} labels={labels} onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />);
  await screen.findByRole('region', { name: 'Affectation des API' });
  await act(async () => undefined);
};
const zone = () => within(screen.getByRole('region', { name: 'Affectation des API' }));
const items = (list: string) => within(zone().getByRole('list', { name: list })).getAllByRole('listitem').map(item => item.textContent?.trim());
const field = (name: string) => zone().getByRole<HTMLSelectElement>('combobox', { name });
const press = async (name: string, description?: string) => act(async () => fireEvent.click(zone().getByRole('button', description ? { name, description } : { name })));
const choose = (name: string, value: string) => fireEvent.change(field(name), { target: { value } });
const send = async (api: string, space: string, button: string) => {
  choose('API', api);
  choose('Espace', space);
  await act(async () => fireEvent.click(within(zone().getByRole('form', { name: 'Affecter ou transférer une API' })).getByRole('button', { name: button })));
};
const said = () => zone().getByRole('status').textContent;
const refuse = (reason: string, ...parameters: string[]) => { throw new FoundryRefusal('refused', reason, parameters); };

afterEach(cleanup);

describe('the assignments of the APIs in the Administration (A4.1)', () => {
  it('AC-01: Nadia assigns api-paiement from the list of the APIs without owner, which it leaves, and reads the trace', async () => {
    const api = foundry();
    await mount(api);
    expect(items('API sans propriétaire')).toEqual(['api-paiementAffecter']);
    await press('Affecter', 'api-paiement');
    expect([field('API').value, document.activeElement]).toEqual(['api-paiement', field('Espace')]);
    await send('api-paiement', 'paiements', 'Affecter');
    expect(api.assignApi).toHaveBeenCalledExactlyOnceWith('api-paiement', 'paiements', []);
    expect(zone().queryByRole('list', { name: 'API sans propriétaire' })).toBeNull();
    expect(zone().getByText('Aucune API sans propriétaire')).not.toBeNull();
    expect(items('API affectées')).toEqual(['api-paiement · Équipe Paiements · paiementsTransférerRetirer l\'affectation']);
    expect(items('Journal des affectations')).toEqual(['api-paiement affectée à paiements Nadia, 2026-12-25']);
    expect([said(), document.activeElement]).toEqual(['api-paiement appartient à Équipe Paiements · paiements', zone().getByRole('heading', { name: 'Affectation des API' })]);
  });

  it('AC-02: transfers an API of a space, whose owner is read with its name', async () => {
    const api = foundry([paiement, facture, { ...facture, api: 'api-perdue', teams: [] }]);
    await mount(api);
    expect(within(field('API')).getAllByRole('option').map(option => option.textContent)).toEqual(
      ['Choisir', 'api-paiement · sans propriétaire', 'api-facture · checkout', 'api-perdue · propriétaire inconnu']);
    expect(zone().getByRole('button', { name: 'Affecter', description: '' })).toHaveProperty('disabled', true);
    await send('api-facture', 'paiements', 'Transférer');
    expect(api.assignApi).toHaveBeenCalledExactlyOnceWith('api-facture', 'paiements', []);
  });

  it.each([
    ['AC-03: gives the API back to the space of its repository', given(facture, 'paiements'), 'api-facture revient à checkout'],
    ['AC-05: leaves the API without owner', given(paiement, 'paiements'), 'api-paiement est sans propriétaire']
  ])('%s once its assignment is withdrawn', async (_what, one, text) => {
    const api = foundry([one]);
    await mount(api);
    await press('Retirer l\'affectation', one.api);
    expect(api.withdrawApiAssignment).toHaveBeenCalledExactlyOnceWith(one.api, []);
    expect(said()).toBe(text);
    expect(zone().queryByRole('list', { name: 'API affectées' })).toBeNull();
    expect(items('Journal des affectations')).toEqual([`${one.api} retirée de paiements Nadia, 2026-12-25`]);
  });

  it('AC-04: the zone is not offered, nor asked for, to a person who does not administer the instance', async () => {
    const api = foundry();
    render(<AdminScreen api={fakeFoundryApi({ ...api, teamSpaces: async () => ({ spaces: ['paiements'], manageable: false, names: [], decisions: [] }) })}
      saveFile={vi.fn()} labels={labels} onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />);
    await act(async () => undefined);
    expect(screen.queryByRole('region', { name: 'Affectation des API' })).toBeNull();
    expect(api.apiAssignments).not.toHaveBeenCalled();
  });

  it('example 7: Nadia reads the partners before an API they read is transferred, and confirms', async () => {
    const api = foundry([{ ...facture, partners: [LUMEN] }]);
    await mount(api);
    await send('api-facture', 'paiements', 'Transférer');
    const asked = zone().getByRole('group', { name: 'Ouverte à Lumen Bank : cet accès suit l\'API', description: 'api-facture appartiendra à Équipe Paiements · paiements' });
    expect(document.activeElement).toBe(asked);
    expect(api.assignApi).not.toHaveBeenCalled();
    await press('Transférer quand même');
    expect(api.assignApi).toHaveBeenCalledExactlyOnceWith('api-facture', 'paiements', ['lumen-bank']);
    expect(zone().queryByRole('group')).toBeNull();
  });

  it('example 7: a partner that came meanwhile is read, then asked about', async () => {
    const api = foundry([{ ...facture, partners: [LUMEN] }]);
    await mount(api);
    await send('api-facture', 'paiements', 'Transférer');
    api.opens('api-facture', LUMEN, NORDIA);
    api.assignApi.mockImplementationOnce(async () => refuse('ApiOpenToPartners', 'Lumen Bank, Nordia'));
    await press('Transférer quand même');
    expect(document.activeElement).toBe(zone().getByRole('group', { name: 'Ouverte à Lumen Bank, Nordia : cet accès suit l\'API' }));
    expect(zone().queryByRole('alert')).toBeNull();
    await press('Transférer quand même');
    expect(api.assignApi).toHaveBeenLastCalledWith('api-facture', 'paiements', ['lumen-bank', 'nordia']);
  });

  it.each([
    ['transferred', async () => send('api-facture', 'checkout', 'Transférer'), 'Aucune API api-facture à affecter'],
    ['withdrawn', async () => press('Retirer l\'affectation', 'api-facture'), 'Affectée à aucun espace']
  ])('says that Foundry no longer knows an API being %s when it left the list with the new reading', async (_what, decide, text) => {
    const api = foundry([given(facture, 'paiements')]);
    await mount(api);
    const refused = async () => refuse('ApiOpenToPartners', 'Nordia');
    api.assignApi.mockImplementationOnce(refused);
    api.withdrawApiAssignment.mockImplementationOnce(refused);
    api.apiAssignments.mockImplementationOnce(async () => ({ apis: [], decisions: [] }));
    await decide();
    expect(zone().queryByRole('group')).toBeNull();
    expect(zone().getByRole('alert').textContent).toBe(text);
  });

  it('says before the decision what follows the API, what does not, and how to find a private one again', async () => {
    await mount(foundry());
    expect(items('Affecter ou transférer une API')).toEqual(['Droits retirés', 'Partenaires suivis', 'Dépôt non suivi', 'Privée, un rôle pour la revoir']);
  });

  it('says why when the partners that came meanwhile cannot be read, and asks nothing', async () => {
    const api = foundry([facture]);
    await mount(api);
    api.assignApi.mockImplementationOnce(async () => refuse('ApiOpenToPartners', 'Nordia'));
    api.apiAssignments.mockImplementationOnce(async () => refuse('ApiAssignmentsUnreadable'));
    await send('api-facture', 'paiements', 'Transférer');
    expect(zone().queryByRole('group')).toBeNull();
    expect(zone().getByRole('alert').textContent).toBe('Le journal des affectations ne se lit plus');
  });

  it('example 7: a withdrawal names the partners too; « Annuler » withdraws nothing', async () => {
    const api = foundry([{ ...given(facture, 'paiements'), partners: [LUMEN, NORDIA] }]);
    await mount(api);
    await press('Retirer l\'affectation', 'api-facture');
    expect(zone().getByRole('group', { name: 'Ouverte à Lumen Bank, Nordia : cet accès suit l\'API', description: 'api-facture ne sera plus affectée à Équipe Paiements · paiements' })).not.toBeNull();
    await press('Annuler');
    expect(document.activeElement).toBe(zone().getByRole('button', { name: 'Retirer l\'affectation', description: 'api-facture' }));
    expect(api.withdrawApiAssignment).not.toHaveBeenCalled();
    await press('Retirer l\'affectation', 'api-facture');
    await press('Retirer quand même');
    expect(api.withdrawApiAssignment).toHaveBeenCalledExactlyOnceWith('api-facture', ['lumen-bank', 'nordia']);
  });

  it('A4.2 AC-01: Nadia reads which partners lose an API that no repository gives to a space, then withdraws it', async () => {
    const api = foundry([{ ...given(facture, 'paiements'), ownerlessOnceWithdrawn: true, partners: [LUMEN, NORDIA] }], {});
    await mount(api);
    await press('Retirer l\'affectation', 'api-facture');
    const asked = zone().getByRole('group', { name: 'Lumen Bank n\'y aura plus accès. Nordia n\'y aura plus accès', description: 'api-facture n\'est plus à Équipe Paiements · paiements, ni à personne' });
    expect(document.activeElement).toBe(asked);
    expect(api.withdrawApiAssignment).not.toHaveBeenCalled();
    await press('Retirer quand même');
    expect(api.withdrawApiAssignment).toHaveBeenCalledExactlyOnceWith('api-facture', ['lumen-bank', 'nordia']);
    expect(said()).toBe('api-facture est sans propriétaire');
  });

  it('A4.2: a transfer still says that the access of the partners follows an API that only its assignment gives to a space', async () => {
    await mount(foundry([{ ...given(facture, 'paiements'), ownerlessOnceWithdrawn: true, partners: [LUMEN] }]));
    await send('api-facture', 'checkout', 'Transférer');
    expect(zone().getByRole('group', { name: 'Ouverte à Lumen Bank : cet accès suit l\'API', description: 'api-facture appartiendra à checkout' })).not.toBeNull();
  });

  it('A4.2: a partner about to lose the API, come since Nadia read it, is asked about before the withdrawal', async () => {
    const api = foundry([{ ...given(facture, 'paiements'), ownerlessOnceWithdrawn: true }], {});
    await mount(api);
    api.opens('api-facture', LUMEN);
    api.withdrawApiAssignment.mockImplementationOnce(async () => refuse('PartnersLoseAccess', 'api-facture (Lumen Bank)', 'lumen-bank:api-facture'));
    await press('Retirer l\'affectation', 'api-facture');
    expect(document.activeElement).toBe(zone().getByRole('group', { name: 'Lumen Bank n\'y aura plus accès' }));
    expect(zone().queryByRole('alert')).toBeNull();
  });

  it('example 7: an API without owner is assigned, not transferred', async () => {
    const api = foundry([{ ...paiement, partners: [LUMEN] }]);
    await mount(api);
    await send('api-paiement', 'paiements', 'Affecter');
    await press('Affecter quand même');
    expect(api.assignApi).toHaveBeenCalledExactlyOnceWith('api-paiement', 'paiements', ['lumen-bank']);
  });

  it('takes the question away when another space is chosen', async () => {
    const api = foundry([{ ...facture, partners: [LUMEN] }]);
    await mount(api);
    await send('api-facture', 'paiements', 'Transférer');
    choose('Espace', 'checkout');
    expect(zone().queryByRole('group')).toBeNull();
  });

  it('says that a private API assigned is seen by its team alone, since Foundry no longer lists it', async () => {
    const api = foundry([paiement]);
    api.assignApi.mockImplementationOnce(async () => ({ apis: [], decisions: [] }));
    await mount(api);
    await send('api-paiement', 'paiements', 'Affecter');
    expect(said()).toBe('api-paiement appartient à Équipe Paiements · paiements, privée');
  });

  it('an API the catalogue holds no more is only withdrawn', async () => {
    await mount(foundry([{ ...given(facture, 'paiements'), version: null }]));
    expect(items('API affectées')).toEqual(['api-facture · Équipe Paiements · paiements · absente du catalogueRetirer l\'affectation']);
    expect(within(field('API')).getAllByRole('option')).toHaveLength(1);
  });

  it('ties a refused assignment to its field, and writes why one is not withdrawn', async () => {
    const api = foundry([given(facture, 'paiements')]);
    api.assignApi.mockImplementationOnce(async () => refuse('ApiAlreadyAssigned'));
    api.withdrawApiAssignment.mockImplementationOnce(async () => refuse('ApiNotAssigned'));
    await mount(api);
    await send('api-facture', 'paiements', 'Transférer');
    expect(zone().getByRole('combobox', { name: 'API', description: 'Déjà affectée à cet espace' })).toBe(document.activeElement);
    await press('Retirer l\'affectation', 'api-facture');
    expect(zone().getByRole('alert').textContent).toBe('Affectée à aucun espace');
  });

  it('writes why the assignments cannot be read, and offers no decision', async () => {
    await mount({ ...foundry(), apiAssignments: async () => refuse('ApiAssignmentsUnreadable') });
    expect(zone().getByRole('alert').textContent).toBe('Le journal des affectations ne se lit plus');
    expect(zone().queryByRole('form')).toBeNull();
  });

  it('sends one decision while the first one is on its way', async () => {
    const assignApi = vi.fn(() => new Promise<ApiAssignments>(() => undefined));
    await mount({ ...foundry(), assignApi });
    await send('api-paiement', 'paiements', 'Affecter');
    await send('api-paiement', 'paiements', 'Affecter');
    expect(assignApi).toHaveBeenCalledOnce();
  });

  it('reads the owners again once a repository is attached to a space', async () => {
    const api = foundry();
    await mount(api);
    await act(async () => fireEvent.click(screen.getByRole('button', { name: 'Dépôts', description: 'checkout' })));
    fireEvent.change(screen.getByRole('textbox', { name: 'Dépôt' }), { target: { value: 'acme/payments-api' } });
    await act(async () => fireEvent.click(screen.getByRole('button', { name: 'Rattacher' })));
    expect(api.apiAssignments).toHaveBeenCalledTimes(2);
  });
});

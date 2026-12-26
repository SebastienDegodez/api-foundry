import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiDeletions, type DeletableApi } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { AdminScreen } from '../AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.deletions.title': 'API supprimées', 'ui.admin.deletions.intro': 'Rien n\'est écrit dans Microcks', 'ui.admin.deletions.field.api': 'API à supprimer', 'ui.admin.deletions.field.choose': 'Choisir',
  'ui.admin.deletions.option': '{0} · {1}', 'ui.admin.deletions.delete': 'Supprimer', 'ui.admin.deletions.confirm.lost': '{0} n\'y aura plus accès.', 'ui.admin.deletions.confirm.closed': 'Aucun partenaire ne la lit.',
  'ui.admin.deletions.confirm.mock': 'Microcks continue de servir son mock.', 'ui.admin.deletions.confirm.consequence': '{0} quitte le catalogue.', 'ui.admin.deletions.confirm.sdk': 'Ses dépôts de SDK restent.',
  'ui.admin.deletions.confirm.go': 'Supprimer {0}', 'ui.admin.deletions.none': 'Aucune API supprimée', 'ui.admin.deletions.what': '{0} · {1}', 'ui.admin.deletions.gone': 'absente de Microcks',
  'ui.admin.deletions.trace': 'supprimée par {0} le {1}', 'ui.admin.deletions.back': '{0} la verra de nouveau.', 'ui.admin.deletions.back.none': 'Aucun partenaire ne la verra.', 'ui.admin.deletions.back.onceImported': '{0} la verra une fois réimportée.',
  'ui.admin.deletions.said.restoredGone': '{0} n\'est plus supprimée, mais Microcks ne la garde plus', 'ui.admin.deletions.restore': 'Restaurer',
  'ui.admin.deletions.restoreFor': 'Restaurer {0}', 'ui.admin.deletions.said.deleted': '{0} est supprimée', 'ui.admin.deletions.said.restored': '{0} est de retour', 'ui.admin.deletions.journal': 'Journal des suppressions',
  'ui.admin.deletions.journal.deleted': '{0} supprimée', 'ui.admin.deletions.journal.restored': '{0} restaurée', 'ui.admin.spaces.journal.trace': '· {0}, {1}', 'ui.admin.spaces.cancel': 'Annuler',
  'ui.admin.claims.title': 'Revendications', 'ui.admin.claims.validate': 'Valider', 'ui.admin.claims.validateFor': 'Valider {0}',
  'ui.admin.apis.title': 'Affectation des API', 'ui.admin.apis.ownerless': 'API sans propriétaire', 'ui.admin.apis.form.title': 'Affecter une API', 'ui.admin.apis.field.api': 'API', 'ui.admin.apis.field.space': 'Espace', 'ui.admin.apis.assign': 'Affecter',
  'ui.admin.spaces.repositories': 'Dépôts', 'ui.admin.spaces.repositories.repository': 'Dépôt', 'ui.admin.spaces.repositories.attach': 'Rattacher',
  'ui.refusal.DeletedApiReadByPartners': 'Lue par {0}', 'ui.refusal.RestoredApiReadByPartners': 'Ouverte à {0}', 'ui.refusal.ApiAlreadyDeleted': 'Déjà supprimée', 'ui.refusal.DeletedApisUnreadable': 'Le journal ne se lit plus'
};
const LUMEN = { company: 'lumen-bank', name: 'Lumen Bank' };
const NORDIA = { company: 'nordia', name: 'Nordia' };
const legacy: DeletableApi = { api: 'api-legacy', version: '2.0.0', partners: [LUMEN] };
const gone = { api: 'api-legacy', version: '2.1.0', teams: ['paiements', 'ghost'], person: 'Nadia', at: '2027-02-03T09:00:00Z', partners: [LUMEN] };
const holding = (apis: DeletableApi[], deleted: ApiDeletions['deleted'] = []): ApiDeletions =>
  ({ apis, deleted, decisions: deleted.map(({ api, person, at }) => ({ api, person, at, deleted: true })) });

// Foundry as far as the zone goes: what it holds now, one API deleted leaving the choice for the list, and back.
function foundry(first: ApiDeletions) {
  let held = first;
  return {
    teamSpaces: async () => ({ spaces: ['paiements'], manageable: true, names: [{ space: 'paiements', name: 'Équipe Paiements' }], decisions: [] }),
    apiAssignments: vi.fn(async () => ({ apis: [{ api: 'api-stock', version: '1.4.0', teams: [], ownerless: true, assignedTo: null, lostOnceWithdrawn: false, partners: [] }], decisions: [] })),
    apiClaims: vi.fn(async () => ({ claims: [{ id: 'c1', api: 'api-stock', space: 'paiements', person: 'Claire', at: '2027-01-12T12:00:00Z', partners: [] }] })),
    apiDeletions: vi.fn(async () => held),
    deleteApi: vi.fn(async (_api: string, _confirmed: string[]): Promise<ApiDeletions> => (held = holding([], [gone]))),
    restoreApi: vi.fn(async (_api: string, _confirmed: string[]): Promise<ApiDeletions> => (held = { ...holding([legacy]), decisions: [{ api: 'api-legacy', person: 'Nadia', at: 'one day', deleted: false }] })),
    now: (next: ApiDeletions) => { held = next; }
  };
}

const mount = async (overrides: Parameters<typeof fakeFoundryApi>[0]) => {
  const view = render(<AdminScreen api={fakeFoundryApi(overrides)} saveFile={vi.fn()} labels={labels} onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />);
  await screen.findByRole('region', { name: 'API supprimées' });
  await act(async () => undefined);
  return view;
};
const zone = () => within(screen.getByRole('region', { name: 'API supprimées' }));
const press = (name: string) => act(async () => fireEvent.click(zone().getByRole('button', { name })));
const choose = (api: string) => fireEvent.change(zone().getByRole('combobox', { name: 'API à supprimer' }), { target: { value: api } });
const title = () => zone().getByRole('heading', { name: 'API supprimées' });
const said = () => zone().getByRole('status').textContent;
const refuse = (reason: string) => { throw new FoundryRefusal('refused', reason, ['Lumen Bank, Nordia']); };
const asked = () => zone().queryByRole('group');
const lines = () => within(zone().getByRole('list', { name: 'API supprimées' })).getAllByRole('listitem').map(item => item.textContent);

afterEach(cleanup);

describe('the deleted APIs in the Administration (A2.9)', () => {
  it('AC-05, AC-01: Nadia reads who loses the API and that its mock stays, then deletes it', async () => {
    const api = foundry(holding([legacy]));
    await mount(api);
    expect(zone().getByText('Aucune API supprimée')).toBeTruthy();
    expect(zone().getByRole<HTMLButtonElement>('button', { name: 'Supprimer' }).disabled).toBe(true);
    choose('api-legacy');
    await press('Supprimer');
    const confirmation = zone().getByRole('group', { name: 'Lumen Bank n\'y aura plus accès. Microcks continue de servir son mock.', description: 'api-legacy quitte le catalogue. Ses dépôts de SDK restent.' });
    expect(document.activeElement).toBe(confirmation);
    expect(api.deleteApi).not.toHaveBeenCalled();
    await press('Annuler');
    expect(asked()).toBeNull();
    expect(document.activeElement).toBe(zone().getByRole('combobox', { name: 'API à supprimer' }));
    await press('Supprimer');
    await press('Supprimer api-legacy');
    expect(api.deleteApi).toHaveBeenCalledWith('api-legacy', ['lumen-bank']);
    expect(said()).toBe('api-legacy est supprimée');
    expect(document.activeElement).toBe(title());
    expect(lines()).toEqual(['api-legacy · 2.1.0 · Équipe Paiements · paiements · ghost · supprimée par Nadia le 2027-02-03Lumen Bank la verra de nouveau.Restaurer']);
    expect(within(zone().getByRole('list', { name: 'Journal des suppressions' })).getByRole('listitem').textContent).toBe('api-legacy supprimée · Nadia, 2027-02-03');
    expect([api.apiAssignments.mock.calls.length, api.apiClaims.mock.calls.length]).toEqual([2, 2]);
  });

  it('takes a deleted API out of the trusted pipelines and of the SDK repositories, then brings it back restored (EP-007)', async () => {
    const api = foundry(holding([legacy]));
    const served = async () => (await api.apiDeletions()).apis.map(one => one.api);
    const known = (name: string) => ({ name, version: '2.0.0', protocol: 'REST', owner: { kind: 'team' as const, teams: ['paiements'] } });
    await mount({
      ...api, sdkRepositories: async () => ({ repositories: [] }),
      catalogue: async () => ({ apis: ['api-paiement', ...await served()].map(known), verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'], recentChanges: [] }),
      trustedPipelines: async () => ({
        readable: true, manageable: true, decisions: [],
        pipelines: (await served()).map(name => ({ api: name, forge: 'GitHub', repository: 'acme/docs', person: 'Claire', at: '2027-01-02T09:00:00Z', sdk: false, suspended: false }))
      })
    });
    const pipelines = within(screen.getByRole('region', { name: 'ui.pipelines.title' }));
    const offered = () => pipelines.getAllByRole('option').map(option => option.textContent);
    const trusted = () => pipelines.queryAllByRole('listitem').length;
    expect([offered(), trusted()]).toEqual([['api-legacy', 'api-paiement'], 1]);
    fireEvent.change(pipelines.getByRole('combobox'), { target: { value: 'api-legacy' } });

    choose('api-legacy');
    await press('Supprimer');
    await press('Supprimer api-legacy');
    expect([offered(), trusted()]).toEqual([['api-paiement'], 0]);
    expect(pipelines.getByRole<HTMLSelectElement>('combobox').value).toBe('api-paiement');

    await press('Restaurer api-legacy');
    expect([offered(), trusted()]).toEqual([['api-legacy', 'api-paiement'], 1]);
  });

  it('is confirmed as well when no partner reads the API, and asks again for another choice', async () => {
    const api = foundry(holding([{ ...legacy, partners: [] }, { api: 'api-stock', version: '1.4.0', partners: [LUMEN, NORDIA] }]));
    await mount(api);
    choose('api-legacy');
    await press('Supprimer');
    expect(zone().getByRole('group', { name: 'Aucun partenaire ne la lit. Microcks continue de servir son mock.' })).toBeTruthy();
    choose('api-stock');
    expect(asked()).toBeNull();
    await press('Supprimer');
    expect(zone().getByRole('group', { name: 'Lumen Bank n\'y aura plus accès. Nordia n\'y aura plus accès. Microcks continue de servir son mock.' })).toBeTruthy();
  });

  it('AC-03: restores an API whose line names the partners who will see it again', async () => {
    const api = foundry(holding([], [gone]));
    await mount(api);
    expect(zone().getByRole('button', { name: 'Restaurer api-legacy', description: 'Lumen Bank la verra de nouveau.' })).toBeTruthy();
    await press('Restaurer api-legacy');
    expect(api.restoreApi).toHaveBeenCalledWith('api-legacy', ['lumen-bank']);
    expect(said()).toBe('api-legacy est de retour');
    expect(zone().getByText('Aucune API supprimée')).toBeTruthy();
    expect(zone().getByRole('option', { name: 'api-legacy · 2.0.0' })).toBeTruthy();
    expect(within(zone().getByRole('list', { name: 'Journal des suppressions' })).getByRole('listitem').textContent).toBe('api-legacy restaurée · Nadia, one day');
  });

  it.each([
    [[], 'Aucun partenaire ne la verra.'],
    [[LUMEN], 'Lumen Bank la verra une fois réimportée.']
  ])('says of an API Microcks holds no more that it is gone, and once restored that it is not back yet (%#)', async (partners, back) => {
    const api = foundry(holding([], [{ ...gone, version: null, teams: [], partners }]));
    await mount(api);
    expect(lines()).toEqual([`api-legacy · absente de Microcks · supprimée par Nadia le 2027-02-03${back}Restaurer`]);
    api.restoreApi.mockImplementationOnce(async () => holding([]));
    await press('Restaurer api-legacy');
    expect(said()).toBe('api-legacy n\'est plus supprimée, mais Microcks ne la garde plus');
  });

  it('asks again when a partner came meanwhile, and says so on the line of an API to restore', async () => {
    const api = foundry(holding([legacy]));
    await mount(api);
    choose('api-legacy');
    await press('Supprimer');
    api.deleteApi.mockImplementationOnce(async () => refuse('DeletedApiReadByPartners'));
    api.now(holding([{ ...legacy, partners: [LUMEN, NORDIA] }]));
    await press('Supprimer api-legacy');
    expect(document.activeElement).toBe(zone().getByRole('group', { name: /Nordia n'y aura plus accès/ }));
    expect(zone().queryByRole('alert')).toBeNull();

    api.now(holding([], [{ ...gone, partners: [LUMEN, NORDIA] }]));
    api.deleteApi.mockImplementationOnce(async () => refuse('DeletedApiReadByPartners'));
    await press('Supprimer api-legacy');
    expect(asked()).toBeNull();
    api.restoreApi.mockImplementationOnce(async () => refuse('RestoredApiReadByPartners'));
    await press('Restaurer api-legacy');
    expect(zone().getByRole('alert').textContent).toBe('Ouverte à Lumen Bank, Nordia');
    expect(document.activeElement).toBe(title());
    expect(zone().getByText('Lumen Bank, Nordia la verra de nouveau.')).toBeTruthy();
  });

  it('reads the list again when someone else deleted the API', async () => {
    const api = foundry(holding([legacy]));
    await mount(api);
    choose('api-legacy');
    await press('Supprimer');
    api.deleteApi.mockImplementationOnce(async () => refuse('ApiAlreadyDeleted'));
    api.now(holding([], [gone]));
    await press('Supprimer api-legacy');
    expect(zone().getByRole('alert').textContent).toBe('Déjà supprimée');
    expect(lines()).toHaveLength(1);
  });

  it('says why the list cannot be read, then shows it once another zone made it read it again', async () => {
    const api = foundry(holding([legacy]));
    api.apiDeletions.mockImplementationOnce(async () => refuse('DeletedApisUnreadable'));
    await mount(api);
    expect(zone().getByRole('alert').textContent).toBe('Le journal ne se lit plus');
    expect(zone().queryByRole('combobox')).toBeNull();
    expect(zone().queryByText('Aucune API supprimée')).toBeNull();
    await act(async () => fireEvent.click(screen.getByRole('button', { name: 'Valider api-stock' })));
    expect(zone().queryByRole('alert')).toBeNull();
    expect(zone().getByRole('combobox')).toBeTruthy();
  });

  it('reads the list again once an API is assigned, then once a repository is attached', async () => {
    const api = foundry(holding([legacy]));
    await mount(api);
    const assignments = within(screen.getByRole('region', { name: 'Affectation des API' }));
    fireEvent.change(assignments.getByRole('combobox', { name: 'API' }), { target: { value: 'api-stock' } });
    fireEvent.change(assignments.getByRole('combobox', { name: 'Espace' }), { target: { value: 'paiements' } });
    await act(async () => fireEvent.click(within(assignments.getByRole('form', { name: 'Affecter une API' })).getByRole('button', { name: 'Affecter' })));
    expect(api.apiDeletions).toHaveBeenCalledTimes(2);
    await act(async () => fireEvent.click(screen.getByRole('button', { name: /^Dépôts/ })));
    fireEvent.change(screen.getByRole('textbox', { name: 'Dépôt' }), { target: { value: 'acme/stock-api' } });
    await act(async () => fireEvent.click(screen.getByRole('button', { name: 'Rattacher' })));
    expect(api.apiDeletions).toHaveBeenCalledTimes(3);
  });

  it('decides one thing at a time, and drops the answer that comes once the screen is left', async () => {
    let answer: (left: ApiDeletions) => void = () => undefined;
    const api = foundry(holding([legacy], [{ ...gone, api: 'api-old' }]));
    api.restoreApi.mockImplementationOnce(() => new Promise(resolve => { answer = resolve; }));
    const view = await mount(api);
    choose('api-legacy');
    await press('Restaurer api-old');
    expect(zone().getAllByRole<HTMLButtonElement>('button').every(button => button.disabled)).toBe(true);
    view.unmount();
    await act(async () => answer(holding([])));
    expect(screen.queryByRole('region', { name: 'API supprimées' })).toBeNull();
  });

  it('AC-04: shows nothing to a person who does not administer the instance', async () => {
    const api = foundry(holding([legacy]));
    render(<AdminScreen api={fakeFoundryApi({ ...api, teamSpaces: async () => ({ spaces: ['paiements'], manageable: false, names: [], decisions: [] }) })} saveFile={vi.fn()} labels={labels}
      onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />);
    await act(async () => undefined);
    expect(screen.queryByRole('region', { name: 'API supprimées' })).toBeNull();
    expect(api.apiDeletions).not.toHaveBeenCalled();
  });
});

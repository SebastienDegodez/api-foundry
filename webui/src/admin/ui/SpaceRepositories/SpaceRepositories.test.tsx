import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type SpaceRepositories } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { AdminScreen } from '../AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.spaces.title': 'Espaces', 'ui.admin.spaces.cancel': 'Annuler', 'ui.admin.spaces.journal.trace': '{0}, {1}', 'ui.admin.spaces.repositories': 'Dépôts',
  'ui.admin.spaces.repositories.title': 'Dépôts de {0}', 'ui.admin.spaces.repositories.none': 'Aucun dépôt', 'ui.admin.spaces.repositories.configured': 'réglage de l\'instance',
  'ui.admin.spaces.repositories.detach': 'Détacher', 'ui.admin.spaces.repositories.detached': '{0} est détaché', 'ui.admin.spaces.repositories.attach': 'Rattacher',
  'ui.admin.spaces.repositories.attach.title': 'Rattacher un dépôt', 'ui.admin.spaces.repositories.attached': '{0} est rattaché', 'ui.setup.contracts.forge': 'Forge',
  'ui.setup.forge.github': 'GitHub', 'ui.setup.forge.azure-devops': 'Azure DevOps', 'ui.admin.spaces.repositories.repository': 'Dépôt',
  'ui.admin.spaces.repositories.hint': 'propriétaire/dépôt', 'ui.admin.spaces.repositories.shared': 'Les API de {0} seront à {1} et à {2}',
  'ui.admin.spaces.repositories.taken': 'Les API de {0} seront à {2} seul, plus à {1}', 'ui.admin.spaces.repositories.confirm': 'Rattacher quand même',
  'ui.admin.spaces.repositories.orphans': 'Une API sans espace n’a plus de propriétaire',
  'ui.admin.spaces.repositories.detach.confirm': 'Détacher quand même', 'ui.admin.spaces.repositories.detach.lost': 'Plus aucun espace n’a les API de {0}',
  'ui.refusal.PartnersLoseAccess': 'Accès perdu : {0}',
  'ui.admin.spaces.repositories.close': 'Fermer', 'ui.admin.spaces.repositories.journal': 'Journal des dépôts', 'ui.admin.spaces.repositories.journal.attached': '{0} rattaché',
  'ui.admin.spaces.repositories.journal.detached': '{0} détaché', 'ui.refusal.RepositoryAttachedElsewhere': 'Déjà rattaché à {0}', 'ui.refusal.RepositoryCoveredElsewhere': 'Déjà rattaché à {0}',
  'ui.refusal.RepositoryNotedByArchived': 'Noté aussi pour {0}', 'ui.refusal.RepositoryCoveredByArchived': 'Compris aussi dans {0}',
  'ui.admin.spaces.repositories.shared.archived': '{0} à {2}, et à {1} si rétabli', 'ui.admin.spaces.repositories.taken.archived': '{0} à {2}, plus à {1}',
  'ui.refusal.RepositoryNameUnreadable': 'Ce nom ne se lit pas', 'ui.refusal.RepositoryNotAttached': 'Cet espace n\'a pas ce dépôt'
};

type Named = { forge: string; repository: string };

// Foundry as far as the zone goes: the repositories of paiements and those of checkout, decided by Nadia on 2026-12-25.
function foundry(held: SpaceRepositories['repositories'] = []) {
  let kept: SpaceRepositories = { space: 'paiements', repositories: held, decisions: [] };
  const decide = (repositories: SpaceRepositories['repositories'], repository: Named, attached: boolean) => {
    kept = { ...kept, repositories, decisions: [{ person: 'Nadia', at: '2026-12-25T10:00:00Z', ...repository, attached }, ...kept.decisions] };
    return kept;
  };
  return {
    teamSpaces: async () => ({ spaces: ['checkout', 'paiements'], manageable: true, names: [], decisions: [] }),
    spaceRepositories: vi.fn(async (space: string) => (space === 'paiements' ? kept : { space, repositories: [], decisions: [] })),
    attachRepository: vi.fn(async (_space: string, repository: Named, _confirmed: string[]) => decide([...kept.repositories, { ...repository, configured: false }], repository, true)),
    detachRepository: vi.fn(async (_space: string, repository: Named, _confirmed: string[]) => decide(kept.repositories.filter(one => one.repository !== repository.repository), repository, false))
  };
}

const mount = (overrides: Parameters<typeof fakeFoundryApi>[0]) =>
  render(<AdminScreen api={fakeFoundryApi(overrides)} saveFile={vi.fn()} labels={labels} onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />);
const open = async (space = 'paiements') => {
  const button = await screen.findByRole('button', { name: 'Dépôts', description: space });
  await act(async () => fireEvent.click(button));
};
const panel = () => within(screen.getByRole('region', { name: 'Dépôts de paiements' }));
const items = (list: string) => within(panel().getByRole('list', { name: list })).getAllByRole('listitem').map(item => item.textContent?.trim());
const field = () => panel().getByRole<HTMLInputElement>('textbox', { name: 'Dépôt' });
const press = async (name: string, description?: string) => act(async () => fireEvent.click(panel().getByRole('button', description ? { name, description } : { name })));
const attach = async (repository: string) => {
  fireEvent.change(field(), { target: { value: repository } });
  await press('Rattacher');
};
const refuse = (reason: string, ...parameters: string[]) => { throw new FoundryRefusal('refused', reason, parameters); };

afterEach(cleanup);

describe('the repositories of a team space in the Administration (A2.8)', () => {
  it('AC-01: Nadia attaches acme/payments-api to paiements, reads it and its trace, then may attach another', async () => {
    const api = foundry();
    mount(api);
    await open();
    expect(document.activeElement).toBe(panel().getByRole('heading', { name: 'Dépôts de paiements' }));
    expect(panel().getByText('Aucun dépôt')).not.toBeNull();
    expect(panel().getByRole('button', { name: 'Rattacher' })).toHaveProperty('disabled', true);
    await attach(' acme/payments-api ');
    expect(api.attachRepository).toHaveBeenCalledWith('paiements', { forge: 'github', repository: 'acme/payments-api' }, []);
    expect(items('Dépôts de paiements')).toEqual(['acme/payments-apiDétacher']);
    expect(items('Journal des dépôts')).toEqual(['acme/payments-api rattaché Nadia, 2026-12-25']);
    expect(panel().getByRole('status').textContent).toBe('acme/payments-api est rattaché');
    expect([field().value, document.activeElement]).toEqual(['', field()]);
  });

  it('example 6: attaches a repository of Azure DevOps, chosen by its forge', async () => {
    const api = foundry();
    mount(api);
    await open();
    fireEvent.change(panel().getByRole('combobox', { name: 'Forge' }), { target: { value: 'azure-devops' } });
    await attach('contoso/Payments/order-api');
    expect(api.attachRepository).toHaveBeenCalledWith('paiements', { forge: 'azure-devops', repository: 'contoso/Payments/order-api' }, []);
  });

  it('AC-02: Nadia detaches it, the journal says so and the focus stays in the zone', async () => {
    const api = foundry([{ forge: 'github', repository: 'acme/payments-api', configured: false }]);
    mount(api);
    await open();
    expect(panel().getByRole('list', { name: 'Dépôts de paiements', description: 'Une API sans espace n’a plus de propriétaire' })).not.toBeNull();
    await press('Détacher', 'acme/payments-api');
    expect(panel().queryByText('Une API sans espace n’a plus de propriétaire')).toBeNull();
    expect(panel().getByRole('status').textContent).toBe('acme/payments-api est détaché');
    expect(api.detachRepository).toHaveBeenCalledWith('paiements', { forge: 'github', repository: 'acme/payments-api' }, []);
    expect(panel().getByText('Aucun dépôt')).not.toBeNull();
    expect(items('Journal des dépôts')).toEqual(['acme/payments-api détaché Nadia, 2026-12-25']);
    expect(document.activeElement).toBe(panel().getByRole('heading', { name: 'Dépôts de paiements' }));
  });

  it('AC-03: a repository the settings attach is told apart, with no button to detach it', async () => {
    mount(foundry([{ forge: 'github', repository: 'acme/checkout-api', configured: true }]));
    await open();
    expect(items('Dépôts de paiements')).toEqual(['acme/checkout-api · réglage de l\'instance']);
    expect(panel().queryByRole('button', { name: 'Détacher' })).toBeNull();
    expect(panel().queryByText('Une API sans espace n’a plus de propriétaire')).toBeNull();
  });

  it.each([
    ['RepositoryAttachedElsewhere', 'Les API de acme/shared-api seront à checkout, livraison et à paiements'],
    ['RepositoryCoveredElsewhere', 'Les API de acme/shared-api seront à paiements seul, plus à checkout, livraison']
  ])('AC-05: a repository of other spaces is attached once Nadia read their names and confirmed (%s)', async (reason, consequence) => {
    const api = foundry();
    api.attachRepository.mockImplementationOnce(async () => refuse(reason, 'checkout, livraison'));
    mount(api);
    await open();
    await attach('acme/shared-api');
    const asked = panel().getByRole('group', { name: 'Déjà rattaché à checkout, livraison', description: consequence });
    expect(document.activeElement).toBe(asked);
    expect(panel().getByText('Aucun dépôt')).not.toBeNull();
    expect(panel().queryByRole('alert')).toBeNull();
    await press('Rattacher quand même');
    expect(api.attachRepository).toHaveBeenLastCalledWith('paiements', { forge: 'github', repository: 'acme/shared-api' }, ['checkout', 'livraison']);
    expect(items('Dépôts de paiements')).toEqual(['acme/shared-apiDétacher']);
    expect(panel().queryByRole('group')).toBeNull();
  });

  it.each([
    ['RepositoryNotedByArchived', 'Noté aussi pour livraison', 'acme/shared-api à paiements, et à livraison si rétabli'],
    ['RepositoryCoveredByArchived', 'Compris aussi dans livraison', 'acme/shared-api à paiements, plus à livraison']
  ])('A2.2: a repository an archived space still notes is attached once Nadia read it too, what she read before kept (%s)', async (reason, question, consequence) => {
    const api = foundry();
    api.attachRepository.mockImplementationOnce(async () => refuse('RepositoryAttachedElsewhere', 'checkout')).mockImplementationOnce(async () => refuse(reason, 'livraison'));
    mount(api);
    await open();
    await attach('acme/shared-api');
    await press('Rattacher quand même');
    expect(document.activeElement).toBe(panel().getByRole('group', { name: question, description: consequence }));
    await press('Rattacher quand même');
    expect(api.attachRepository).toHaveBeenLastCalledWith('paiements', { forge: 'github', repository: 'acme/shared-api' }, ['checkout', 'livraison']);
    expect(items('Dépôts de paiements')).toEqual(['acme/shared-apiDétacher']);
  });

  it.each([
    ['« Annuler »', () => press('Annuler')],
    ['another name', async () => { fireEvent.change(field(), { target: { value: 'acme/other-api' } }); }]
  ])('AC-05: %s attaches nothing and takes the question away', async (_what, leave) => {
    const api = foundry();
    api.attachRepository.mockImplementationOnce(async () => refuse('RepositoryAttachedElsewhere', 'checkout'));
    mount(api);
    await open();
    await attach('acme/shared-api');
    await leave();
    expect(panel().queryByRole('group')).toBeNull();
    expect(api.attachRepository).toHaveBeenCalledOnce();
  });

  it('ties a refused name to its field, which stays filled', async () => {
    mount({ ...foundry(), attachRepository: async () => refuse('RepositoryNameUnreadable') });
    await open();
    await attach('acme/*');
    const refused = panel().getByRole('textbox', { name: 'Dépôt', description: 'propriétaire/dépôt Ce nom ne se lit pas' });
    expect([refused.getAttribute('aria-invalid'), field().value, document.activeElement]).toEqual(['true', 'acme/*', refused]);
    expect(panel().getByRole('alert').textContent).toBe('Ce nom ne se lit pas');
  });

  it('writes why a repository is not detached, and why the repositories cannot be read', async () => {
    const api = { ...foundry([{ forge: 'github', repository: 'acme/payments-api', configured: false }]), detachRepository: async () => refuse('RepositoryNotAttached') };
    mount(api);
    await open();
    await press('Détacher', 'acme/payments-api');
    expect(panel().getByRole('alert').textContent).toBe('Cet espace n\'a pas ce dépôt');
    api.spaceRepositories.mockRejectedValueOnce(new Error('unreachable'));
    await open();
    expect(panel().getByRole('alert').textContent).toBe('unreachable');
    expect(panel().queryByRole('form')).toBeNull();
  });

  const losing = async () => {
    const api = foundry([{ forge: 'github', repository: 'acme/factures', configured: false }, { forge: 'github', repository: 'acme/payments-api', configured: false }]);
    api.detachRepository.mockImplementationOnce(async () => refuse('PartnersLoseAccess', 'api-facture (Lumen Bank, Nova Pay)', 'lumen-bank:api-facture', 'nova-pay:api-facture'));
    mount(api);
    await open();
    await press('Détacher', 'acme/factures');
    return api;
  };

  it('a detachment that takes an API away from its partners names them, and is done once Nadia confirmed what she read', async () => {
    const api = await losing();
    const asked = panel().getByRole('group', { name: 'Accès perdu : api-facture (Lumen Bank, Nova Pay)', description: 'Plus aucun espace n’a les API de acme/factures' });
    expect(document.activeElement).toBe(asked);
    expect(panel().queryByRole('alert')).toBeNull();
    expect(items('Dépôts de paiements')).toHaveLength(2);
    await press('Détacher quand même');
    expect(api.detachRepository).toHaveBeenLastCalledWith('paiements', { forge: 'github', repository: 'acme/factures' }, ['lumen-bank:api-facture', 'nova-pay:api-facture']);
    expect(items('Dépôts de paiements')).toEqual(['acme/payments-apiDétacher']);
    expect(panel().queryByRole('group')).toBeNull();
    expect(panel().getByRole('status').textContent).toBe('acme/factures est détaché');
  });

  it('« Annuler » detaches nothing and gives the focus back to the button of the repository', async () => {
    const api = await losing();
    await press('Annuler');
    expect(panel().queryByRole('group')).toBeNull();
    expect(document.activeElement).toBe(panel().getByRole('button', { name: 'Détacher', description: 'acme/factures' }));
    expect(api.detachRepository).toHaveBeenCalledOnce();
  });

  it('a partner that came since Nadia read them is asked about in turn', async () => {
    const api = await losing();
    api.detachRepository.mockImplementationOnce(async () => refuse('PartnersLoseAccess', 'api-facture (Nordia)', 'nordia:api-facture'));
    await press('Détacher quand même');
    expect(document.activeElement).toBe(panel().getByRole('group', { name: 'Accès perdu : api-facture (Nordia)' }));
    await press('Détacher quand même');
    expect(api.detachRepository).toHaveBeenLastCalledWith('paiements', { forge: 'github', repository: 'acme/factures' }, ['nordia:api-facture']);
  });

  it('sends one decision while the first one is on its way', async () => {
    const attachRepository = vi.fn(() => new Promise<SpaceRepositories>(() => undefined));
    mount({ ...foundry(), attachRepository });
    await open();
    await attach('acme/payments-api');
    await press('Rattacher');
    expect(attachRepository).toHaveBeenCalledOnce();
  });

  it('shows the space opened last, and gives the focus back to its button once closed', async () => {
    const api = foundry([{ forge: 'github', repository: 'acme/payments-api', configured: false }]);
    let answer: (late: SpaceRepositories) => void = () => undefined;
    api.spaceRepositories.mockImplementationOnce(() => new Promise(resolve => { answer = resolve; }));
    mount(api);
    await open('checkout');
    await open('paiements');
    await act(async () => answer({ space: 'checkout', repositories: [{ forge: 'github', repository: 'acme/late', configured: false }], decisions: [] }));
    expect(items('Dépôts de paiements')).toEqual(['acme/payments-apiDétacher']);
    await press('Fermer');
    expect(screen.queryByRole('region', { name: 'Dépôts de paiements' })).toBeNull();
    expect(document.activeElement).toBe(screen.getByRole('button', { name: 'Dépôts', description: 'paiements' }));
  });
});

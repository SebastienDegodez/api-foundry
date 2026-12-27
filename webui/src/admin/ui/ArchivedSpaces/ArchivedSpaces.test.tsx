import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type SpaceArchives, type SpaceRestored } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { AdminScreen } from '../AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.spaces.title': 'Espaces', 'ui.admin.spaces.none': 'Aucun espace', 'ui.admin.spaces.cancel': 'Annuler', 'ui.admin.spaces.journal.trace': '· {0}, {1}', 'ui.admin.spaces.rename': 'Renommer',
  'ui.admin.spaces.rename.title': 'Renommer {0}', 'ui.admin.spaces.repositories': 'Dépôts', 'ui.admin.spaces.repositories.title': 'Dépôts de {0}',
  'ui.admin.spaces.archives': 'Espaces archivés', 'ui.admin.spaces.archives.none': 'Aucun espace archivé', 'ui.admin.spaces.archives.trace': 'archivé par {0} le {1}',
  'ui.admin.spaces.archives.archive': 'Archiver', 'ui.admin.spaces.archives.archiveFor': 'Archiver {0}', 'ui.admin.spaces.archives.asked': 'Une fois {0} archivé, plus personne n\'y travaille.',
  'ui.admin.spaces.archives.consequence': 'Son trafic est refusé.', 'ui.admin.spaces.archives.kept': 'Rien n\'est effacé.', 'ui.admin.spaces.archives.restore': 'Rétablir', 'ui.admin.spaces.archives.restoreFor': 'Rétablir {0}',
  'ui.admin.spaces.archives.said.archived': '{0} est archivé.', 'ui.admin.spaces.archives.said.restored': '{0} est rétabli.', 'ui.admin.spaces.archives.journal': 'Journal des archivages',
  'ui.admin.spaces.archives.said.shared': '{0} est partagé avec {1}.', 'ui.admin.spaces.archives.said.shared.unknown': 'Partages inconnus.',
  'ui.admin.spaces.archives.journal.archived': '{0} archivé', 'ui.admin.spaces.archives.journal.restored': '{0} rétabli',
  'ui.refusal.SpaceOwnsApis': '{0} API à transférer d\'abord : {1}', 'ui.refusal.SpaceNotArchived': '{0} n\'est pas archivé', 'ui.refusal.ArchivedSpacesUnreadable': 'Le journal ne se lit plus'
};
const LIVRAISON = 'Livraison · livraison';

// Foundry as far as the zone goes: livraison and paiements, and what Nadia archives on 2027-02-03.
function foundry(archived = false) {
  let gone = archived;
  const archivings = (): SpaceArchives => {
    const trace = { person: 'Nadia', at: '2027-02-03T09:00:00Z' };
    return { spaces: gone ? [{ space: 'livraison', name: 'Livraison', ...trace }] : [], decisions: gone || archived ? [{ ...trace, space: 'livraison', archived: gone }] : [] };
  };
  return {
    teamSpaces: vi.fn(async () => ({ spaces: gone ? ['paiements'] : ['livraison', 'paiements'], manageable: true, names: gone ? [] : [{ space: 'livraison', name: 'Livraison' }], decisions: [] })),
    apiClaims: vi.fn(async () => ({ claims: [] })),
    apiAssignments: vi.fn(async () => ({ apis: [], decisions: [] })),
    apiDeletions: vi.fn(async () => ({ apis: [], deleted: [], decisions: [] })),
    spaceArchives: vi.fn(async () => archivings()),
    archiveSpace: vi.fn(async (_space: string): Promise<SpaceArchives> => {
      gone = true;
      return archivings();
    }),
    restoreSpace: vi.fn(async (_space: string): Promise<SpaceRestored> => {
      gone = false;
      return { ...archivings(), shared: [] };
    })
  };
}

const mount = async (overrides: Parameters<typeof fakeFoundryApi>[0]) => {
  const onNamed = vi.fn();
  render(<AdminScreen api={fakeFoundryApi(overrides)} saveFile={vi.fn()} labels={labels} onBack={vi.fn()} onNamed={onNamed} onMembers={vi.fn()} onRefusal={vi.fn()} />);
  await screen.findByRole('region', { name: 'Espaces' });
  await act(async () => undefined);
  return onNamed;
};
const zone = () => within(screen.getByRole('region', { name: 'Espaces' }));
const press = (name: string) => act(async () => fireEvent.click(zone().getByRole('button', { name })));
const lines = (list: string) => within(zone().queryByRole('list', { name: list }) ?? document.createElement('ul')).queryAllByRole('listitem').map(item => item.textContent);
const said = () => zone().getAllByRole('status').map(output => output.textContent).join('');
const title = () => zone().getByRole('heading', { name: 'Espaces archivés' });
const asked = () => zone().queryByRole('group');
const refuse = (reason: string, ...parameters: string[]) => { throw new FoundryRefusal('refused', reason, parameters); };

afterEach(cleanup);

describe('the archived team spaces in the Administration (A2.2)', () => {
  it('AC-01: Nadia reads what archiving does, then archives livraison, which leaves the spaces, with her name and the date', async () => {
    const api = foundry();
    const onNamed = await mount(api);
    expect(zone().getByText('Aucun espace archivé')).toBeTruthy();
    await press(`Archiver ${LIVRAISON}`);
    const confirmation = zone().getByRole('group', { name: `Une fois ${LIVRAISON} archivé, plus personne n'y travaille.`, description: 'Son trafic est refusé. Rien n\'est effacé.' });
    expect(document.activeElement).toBe(confirmation);
    expect(api.archiveSpace).not.toHaveBeenCalled();
    await act(async () => fireEvent.click(within(confirmation).getByRole('button', { name: `Archiver ${LIVRAISON}` })));
    expect(api.archiveSpace).toHaveBeenCalledExactlyOnceWith('livraison');
    expect(asked()).toBeNull();
    expect(said()).toBe(`${LIVRAISON} est archivé.`);
    expect(document.activeElement).toBe(title());
    expect(lines('Espaces')).toEqual([expect.stringMatching(/^paiements/)]);
    expect(lines('Espaces archivés')).toEqual([`${LIVRAISON} · archivé par Nadia le 2027-02-03Rétablir`]);
    expect(lines('Journal des archivages')).toEqual(['livraison archivé · Nadia, 2027-02-03']);
    expect(onNamed).toHaveBeenCalledOnce();
    expect([api.apiClaims, api.apiAssignments, api.apiDeletions].map(read => read.mock.calls.length)).toEqual([2, 2, 2]);
  });

  it('gives nothing up when Nadia cancels, the focus back on the button', async () => {
    const api = foundry();
    await mount(api);
    await press(`Archiver ${LIVRAISON}`);
    await press('Annuler');
    expect(asked()).toBeNull();
    expect(document.activeElement).toBe(zone().getByRole('button', { name: `Archiver ${LIVRAISON}` }));
    expect(api.archiveSpace).not.toHaveBeenCalled();
  });

  it('AC-02: reads which APIs paiements must transfer first, under the confirmation that stays open', async () => {
    const api = { ...foundry(), archiveSpace: vi.fn(async () => refuse('SpaceOwnsApis', '2', 'api-facture, api-paiement', '0')) };
    await mount(api);
    await press('Archiver paiements');
    await act(async () => fireEvent.click(within(asked()!).getByRole('button', { name: 'Archiver paiements' })));
    expect(within(asked()!).getByRole('alert').textContent).toBe('2 API à transférer d\'abord : api-facture, api-paiement');
    expect(lines('Espaces')).toHaveLength(2);
    expect(lines('Espaces archivés')).toEqual([]);
    await press('Annuler');
    expect(zone().queryByRole('alert')).toBeNull();
  });

  it('AC-03: restores livraison from the list, which comes back among the spaces', async () => {
    const api = foundry(true);
    await mount(api);
    expect(lines('Espaces')).toHaveLength(1);
    await press(`Rétablir ${LIVRAISON}`);
    expect(api.restoreSpace).toHaveBeenCalledExactlyOnceWith('livraison');
    expect(said()).toBe(`${LIVRAISON} est rétabli.`);
    expect(document.activeElement).toBe(title());
    expect(lines('Espaces')).toHaveLength(2);
    expect(zone().getByText('Aucun espace archivé')).toBeTruthy();
    expect(lines('Journal des archivages')).toEqual(['livraison rétabli · Nadia, 2027-02-03']);
  });

  it.each([
    [[{ forge: 'github', repository: 'acme/colis-api', spaces: ['paiements', 'stock'] }, { forge: 'github', repository: 'acme/livraison-api', spaces: ['paiements'] }],
      'acme/colis-api est partagé avec paiements, stock. acme/livraison-api est partagé avec paiements.'],
    [null, 'Partages inconnus.']
  ])('says, once livraison is restored, which repositories it now shares: %j', async (shared, text) => {
    const api = foundry(true);
    api.restoreSpace.mockImplementationOnce(async () => ({ spaces: [], decisions: [], shared }));
    await mount(api);
    await press(`Rétablir ${LIVRAISON}`);
    expect(said()).toBe(`${LIVRAISON} est rétabli. ${text}`);
  });

  it('restores a space without closing what is asked about another', async () => {
    await mount(foundry(true));
    await press('Archiver paiements');
    await press(`Rétablir ${LIVRAISON}`);
    expect(said()).toBe(`${LIVRAISON} est rétabli.`);
    expect(asked()).toBe(zone().getByRole('group', { name: 'Une fois paiements archivé, plus personne n\'y travaille.' }));
  });

  it('reads the list again when another administrator restored the space meanwhile', async () => {
    const api = { ...foundry(true), restoreSpace: vi.fn(async (space: string) => refuse('SpaceNotArchived', space)) };
    await mount(api);
    await press(`Rétablir ${LIVRAISON}`);
    expect(zone().getByRole('alert').textContent).toBe('livraison n\'est pas archivé');
    expect(api.spaceArchives).toHaveBeenCalledTimes(2);
  });

  it('takes the forms opened on the space away with it', async () => {
    await mount(foundry());
    const row = within(within(zone().getByRole('list', { name: 'Espaces' })).getAllByRole('listitem')[0]!);
    fireEvent.click(row.getByRole('button', { name: 'Renommer' }));
    await act(async () => fireEvent.click(row.getByRole('button', { name: 'Dépôts' })));
    expect(zone().getByRole('form', { name: `Renommer ${LIVRAISON}` })).toBeTruthy();
    expect(zone().getByRole('heading', { name: `Dépôts de ${LIVRAISON}` })).toBeTruthy();
    await press(`Archiver ${LIVRAISON}`);
    await act(async () => fireEvent.click(within(asked()!).getByRole('button', { name: `Archiver ${LIVRAISON}` })));
    expect(zone().queryByRole('form', { name: `Renommer ${LIVRAISON}` })).toBeNull();
    expect(zone().queryByRole('heading', { name: `Dépôts de ${LIVRAISON}` })).toBeNull();
  });

  it('archives once, whatever the clicks, and says why the archived spaces cannot be read', async () => {
    let answer: (archives: SpaceArchives) => void = () => undefined;
    const api = { ...foundry(), archiveSpace: vi.fn(() => new Promise<SpaceArchives>(resolve => { answer = resolve; })), spaceArchives: async () => refuse('ArchivedSpacesUnreadable') };
    await mount(api);
    expect(zone().getByRole('alert').textContent).toBe('Le journal ne se lit plus');
    expect(zone().queryByText('Aucun espace archivé')).toBeNull();
    await press(`Archiver ${LIVRAISON}`);
    const go = within(asked()!).getByRole('button', { name: `Archiver ${LIVRAISON}` });
    await act(async () => fireEvent.click(go));
    await act(async () => fireEvent.click(go));
    expect(api.archiveSpace).toHaveBeenCalledOnce();
    await act(async () => answer({ spaces: [], decisions: [] }));
    expect(asked()).toBeNull();
  });
});

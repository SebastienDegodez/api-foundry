import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type SpaceDecision, type TeamSpaces } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { AdminScreen } from '../AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.spaces.title': 'Espaces', 'ui.admin.spaces.none': 'Aucun espace', 'ui.admin.spaces.field.space': 'Identifiant',
  'ui.admin.spaces.field.name': 'Nom affiché', 'ui.admin.spaces.create': 'Créer l\'espace', 'ui.admin.spaces.create.title': 'Créer un espace',
  'ui.admin.spaces.create.hint': 'Un groupe de ce nom est Contributeur', 'ui.admin.spaces.created': '{0} est créé ; un groupe {1} y est Contributeur', 'ui.admin.spaces.name.hint': 'Une lettre au moins', 'ui.refusal.SpaceNameUnreadable': 'Ce nom ne se lit pas', 'ui.admin.spaces.members': 'Membres',
  'ui.admin.spaces.rename': 'Renommer', 'ui.admin.spaces.rename.title': 'Renommer {0}', 'ui.admin.spaces.save': 'Enregistrer', 'ui.admin.spaces.cancel': 'Annuler',
  'ui.admin.spaces.journal': 'Journal des espaces', 'ui.admin.spaces.journal.created': '{0} : créé, « {1} »', 'ui.admin.spaces.journal.renamed': '{0} : {1} → {2}',
  'ui.admin.spaces.journal.noName': 'aucun nom', 'ui.admin.spaces.journal.trace': '{0}, {1}', 'ui.refusal.SpaceIdentifierTaken': 'Cet identifiant est déjà pris'
};

// Foundry as far as the zone goes: the spaces, created and named by Nadia on 2026-12-25.
function foundry(...spaces: string[]) {
  let kept: TeamSpaces = { spaces, manageable: true, names: [], decisions: [] };
  const decide = async (space: string, name: string, created: boolean) => {
    if (created && kept.spaces.includes(space)) {
      throw new FoundryRefusal('taken', 'SpaceIdentifierTaken');
    }
    const from = kept.names.find(named => named.space === space)?.name ?? null;
    const decision: SpaceDecision = { person: 'Nadia', at: '2026-12-25T10:00:00Z', space, created, from, to: name };
    kept = {
      ...kept, spaces: [...new Set([...kept.spaces, space])].sort(), names: [...kept.names.filter(named => named.space !== space), { space, name }], decisions: [decision, ...kept.decisions]
    };
    return kept;
  };
  return {
    teamSpaces: async () => kept,
    createTeamSpace: vi.fn((space: string, name: string) => decide(space, name, true)),
    renameTeamSpace: vi.fn((space: string, name: string) => decide(space, name, false))
  };
}

const mount = (overrides: Parameters<typeof fakeFoundryApi>[0]) => {
  const told = { onNamed: vi.fn(), onMembers: vi.fn(), onRefusal: vi.fn() };
  render(<AdminScreen api={fakeFoundryApi(overrides)} saveFile={vi.fn()} labels={labels} onBack={vi.fn()} {...told} />);
  return told;
};
const zone = async () => within(await screen.findByRole('region', { name: 'Espaces' }));
const items = async (list: string) => within((await zone()).getByRole('list', { name: list })).queryAllByRole('listitem').map(item => item.firstChild?.textContent?.trim());
const write = (form: string, field: string, value: string) =>
  fireEvent.change(within(screen.getByRole('form', { name: form })).getByRole('textbox', { name: field }), { target: { value } });
const create = async (space: string, name: string) => {
  await zone();
  write('Créer un espace', 'Identifiant', space);
  write('Créer un espace', 'Nom affiché', name);
  await act(async () => fireEvent.click(screen.getByRole('button', { name: 'Créer l\'espace' })));
};
const rename = async (space: string, name: string) => {
  fireEvent.click((await zone()).getByRole('button', { name: 'Renommer', description: space }));
  write(`Renommer ${space}`, 'Nom affiché', name);
  await act(async () => fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' })));
};

afterEach(cleanup);

describe('the « Espaces » zone of the Administration (A2.2)', () => {
  it('AC-01: Nadia creates paiements, read with its name, traced, and opens its members next', async () => {
    const api = foundry();
    const { onNamed, onMembers } = mount(api);
    expect((await zone()).getByText('Aucun espace')).not.toBeNull();
    expect(screen.getByRole('button', { name: 'Créer l\'espace' })).toHaveProperty('disabled', true);
    await create(' paiements ', ' Équipe Paiements ');
    expect(api.createTeamSpace).toHaveBeenCalledWith('paiements', 'Équipe Paiements');
    expect(await items('Espaces')).toEqual(['Équipe Paiements · paiements']);
    expect(await items('Journal des espaces')).toEqual(['paiements : créé, « Équipe Paiements »']);
    expect(screen.getByText('Nadia, 2026-12-25')).not.toBeNull();
    expect((await zone()).getByRole('status').textContent).toBe('Équipe Paiements · paiements est créé ; un groupe paiements y est Contributeur');
    expect(onNamed).toHaveBeenCalledOnce();
    const members = screen.getByRole('button', { name: 'Membres' });
    expect(document.activeElement).toBe(members);
    fireEvent.click(members);
    expect(onMembers).toHaveBeenCalledWith('paiements');
  });

  it('AC-02: Nadia renames it, the identifier stays and the journal keeps the name replaced', async () => {
    mount(foundry('paiements'));
    await rename('paiements', 'Équipe Paiements');
    await rename('Équipe Paiements · paiements', 'Paiements Europe');
    expect(await items('Espaces')).toEqual(['Paiements Europe · paiements']);
    expect(await items('Journal des espaces')).toEqual(['paiements : Équipe Paiements → Paiements Europe', 'paiements : aucun nom → Équipe Paiements']);
    expect(document.activeElement).toBe(screen.getByRole('button', { name: 'Renommer' }));
    expect(screen.queryByRole('form', { name: /^Renommer/ })).toBeNull();
  });

  it('AC-03: a taken identifier is refused under the form, whose fields stay filled, and the space keeps its name', async () => {
    mount(foundry('paiements'));
    await create('paiements', 'Autre');
    expect((await zone()).getByRole('alert').textContent).toBe('Cet identifiant est déjà pris');
    const identifier = screen.getByRole('textbox', { name: 'Identifiant', description: 'Un groupe de ce nom est Contributeur Cet identifiant est déjà pris' });
    expect(identifier).toHaveProperty('value', 'paiements');
    expect([identifier.getAttribute('aria-invalid'), document.activeElement]).toEqual(['true', identifier]);
    expect(screen.getByRole('textbox', { name: 'Nom affiché', description: 'Une lettre au moins' }).getAttribute('aria-invalid')).toBeNull();
    expect(await items('Espaces')).toEqual(['paiements']);
  });

  it('ties a name refused to its field, in the form that gives it', async () => {
    mount({ ...foundry('paiements'), renameTeamSpace: async () => { throw new FoundryRefusal('unreadable', 'SpaceNameUnreadable'); } });
    await rename('paiements', '---');
    const name = within(screen.getByRole('form', { name: 'Renommer paiements' })).getByRole('textbox', { name: 'Nom affiché', description: 'Une lettre au moins Ce nom ne se lit pas' });
    expect([name.getAttribute('aria-invalid'), document.activeElement]).toEqual(['true', name]);
  });

  it('sends one creation while the first one is on its way, its button still in use', async () => {
    const api = { ...foundry(), createTeamSpace: vi.fn(() => new Promise<TeamSpaces>(() => undefined)) };
    mount(api);
    await create('paiements', 'Équipe Paiements');
    const button = screen.getByRole('button', { name: 'Créer l\'espace' });
    expect(button).toHaveProperty('disabled', false);
    await act(async () => fireEvent.click(button));
    expect(api.createTeamSpace).toHaveBeenCalledOnce();
  });

  it('writes the refusal of a new name under its form, which « Annuler » closes', async () => {
    mount({ ...foundry('paiements'), renameTeamSpace: async () => { throw new Error('unreachable'); } });
    await rename('paiements', 'Paiements Europe');
    expect(within(screen.getByRole('form', { name: 'Renommer paiements' })).getByRole('alert').textContent).toBe('unreachable');
    fireEvent.click(screen.getByRole('button', { name: 'Annuler' }));
    expect(screen.queryByRole('form', { name: 'Renommer paiements' })).toBeNull();
    expect((await zone()).queryByRole('alert')).toBeNull();
  });

  it('shows a hostile name as the text it is', async () => {
    mount(foundry());
    await create('paiements', '<img src=x onerror=alert(1)> [x](javascript:1)');
    expect(await items('Espaces')).toEqual(['<img src=x onerror=alert(1)> [x](javascript:1) · paiements']);
    expect((await zone()).queryByRole('img')).toBeNull();
  });

  it('AC-04: is not offered to who does not administer the instance', async () => {
    mount({ teamSpaces: async () => ({ spaces: ['checkout'], manageable: false, names: [], decisions: [] }) });
    await act(async () => undefined);
    expect(screen.queryByRole('region', { name: 'Espaces' })).toBeNull();
  });

  it('reports why the spaces cannot be read', async () => {
    const { onRefusal } = mount({ teamSpaces: async () => { throw new Error('unreachable'); } });
    await act(async () => undefined);
    expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'unreachable' }));
  });
});

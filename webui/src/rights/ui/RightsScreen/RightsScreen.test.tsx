import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type RoleHolder, type SpaceRole, type SpaceRoles } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { RightsScreen } from './RightsScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.rights.space': 'Espace', 'ui.rights.noSpace': 'Aucun espace', 'ui.rights.holders.title': 'Qui a un rôle', 'ui.rights.nobody': 'Personne n\'a de rôle',
  'ui.rights.kind.group': 'Groupe', 'ui.rights.kind.person': 'Personne', 'ui.rights.role': 'Rôle', 'ui.rights.role.reader': 'Lecteur',
  'ui.rights.role.contributor': 'Contributeur', 'ui.rights.role.administrator': 'Administrateur d\'espace', 'ui.rights.givenBy': '{0}, {1}',
  'ui.rights.atTheStart': 'Au départ', 'ui.rights.roleOf': 'Rôle de {0}', 'ui.rights.withdrawFrom': 'Retirer le rôle de {0}',
  'ui.rights.who': 'Groupe, ou e-mail d\'une personne', 'ui.rights.give': 'Donner le rôle', 'ui.rights.journal.title': 'Journal des rôles',
  'ui.rights.journal.line': '{0} : {1} → {2}', 'ui.rights.journal.none': 'Aucun changement', 'ui.rights.noRole': 'aucun',
  'ui.rights.permissions.title': 'Ce que chaque rôle permet', 'ui.refusal.MalformedRequest': 'Demande illisible', 'ui.refusal.NotAnAdministrator': 'Réservé'
};

// Foundry as far as the screen goes: the roles of each space, changed by each decision of Thomas on 2026-12-23.
function foundry(...spaces: string[]) {
  const kept = new Map(spaces.map((space): [string, SpaceRoles] => [space, { space, roles: [{ kind: 'group', name: space, role: 'contributor' }], decisions: [] }]));
  const decide = async (space: string, holder: RoleHolder, to: SpaceRole | null) => {
    const before = kept.get(space)!;
    const same = (one: RoleHolder) => one.kind === holder.kind && one.name === holder.name;
    const from = before.roles.find(same)?.role ?? null;
    const others = before.roles.filter(one => !same(one));
    const after: SpaceRoles = {
      space,
      roles: to ? [...others, { ...holder, role: to }] : others,
      decisions: [{ ...holder, person: 'Thomas', at: '2026-12-23T10:00:00Z', from, to }, ...before.decisions]
    };
    kept.set(space, after);
    return after;
  };
  return {
    teamSpaces: async () => ({ spaces }),
    spaceRoles: async (space: string) => kept.get(space)!,
    giveRole: vi.fn((space: string, holder: RoleHolder, role: SpaceRole) => decide(space, holder, role)),
    withdrawRole: vi.fn((space: string, holder: RoleHolder) => decide(space, holder, null))
  };
}

const mount = (overrides: Parameters<typeof fakeFoundryApi>[0], teamSpace = 'payments-team', onRefusal = vi.fn()) => {
  render(<RightsScreen api={fakeFoundryApi(overrides)} labels={labels} teamSpace={teamSpace} onRefusal={onRefusal} />);
  return onRefusal;
};
const holders = async () => within(await screen.findByRole('table', { name: 'Qui a un rôle' }));
const rows = async () => (await holders()).getAllByRole('row').slice(1).map(row => {
  const [kind, , by] = within(row).getAllByRole('cell').map(cell => cell.textContent);
  return `${within(row).getByRole('rowheader').firstChild?.textContent} · ${kind} · ${(within(row).getByRole('combobox') as HTMLSelectElement).selectedOptions[0]?.text} · ${by}`;
});
const journal = () => within(screen.getByRole('list', { name: 'Journal des rôles' })).getAllByRole('listitem').map(line => line.textContent);
const give = (who: string, role: SpaceRole) => {
  fireEvent.change(screen.getByRole('textbox', { name: 'Groupe, ou e-mail d\'une personne' }), { target: { value: who } });
  fireEvent.change(screen.getByRole('combobox', { name: 'Rôle' }), { target: { value: role } });
  fireEvent.click(screen.getByRole('button', { name: 'Donner le rôle' }));
};

afterEach(cleanup);

describe('the « Droits » screen of the Administration (A2.2)', () => {
  it('AC-01: shows the group of the team as Contributeur from the start', async () => {
    mount(foundry('checkout-team', 'payments-team'));
    expect(await rows()).toEqual(['payments-team · Groupe · Contributeur · Au départ']);
    expect(screen.getByText('Aucun changement')).not.toBeNull();
    expect(screen.getByRole('table', { name: 'Ce que chaque rôle permet' })).not.toBeNull();
  });

  it('AC-05: Thomas names Karim Lecteur by their address, raises them, then withdraws the role, and the journal names each decision', async () => {
    const api = foundry('payments-team');
    mount(api);
    await holders();
    expect(screen.getByRole('button', { name: 'Donner le rôle' })).toHaveProperty('disabled', true);
    give(' karim@acme.example', 'reader');
    await waitFor(async () => expect(await rows()).toContain('karim@acme.example · Personne · Lecteur · Thomas, 2026-12-23'));
    expect(screen.getByRole('textbox')).toHaveProperty('value', '');
    fireEvent.change(screen.getByRole('combobox', { name: 'Rôle de karim@acme.example' }), { target: { value: 'administrator' } });
    await waitFor(async () => expect(await rows()).toContain('karim@acme.example · Personne · Administrateur d\'espace · Thomas, 2026-12-23'));
    fireEvent.click(screen.getByRole('button', { name: 'Retirer le rôle de karim@acme.example' }));
    await waitFor(async () => expect(await rows()).toHaveLength(1));
    expect(journal()).toEqual([
      'karim@acme.example : Administrateur d\'espace → aucunThomas, 2026-12-23',
      'karim@acme.example : Lecteur → Administrateur d\'espaceThomas, 2026-12-23',
      'karim@acme.example : aucun → LecteurThomas, 2026-12-23'
    ]);
    expect(api.withdrawRole).toHaveBeenCalledWith('payments-team', { kind: 'person', name: 'karim@acme.example' });
  });

  it('reads the roles of the space chosen, and drops what the previous one answers late', async () => {
    let late: (roles: SpaceRoles) => void = () => {};
    const api = foundry('checkout-team', 'payments-team');
    mount({ ...api, spaceRoles: space => (space === 'payments-team' ? new Promise(resolve => { late = resolve; }) : api.spaceRoles(space)) });
    fireEvent.change(await screen.findByRole('combobox', { name: 'Espace' }), { target: { value: 'checkout-team' } });
    expect(await rows()).toEqual(['checkout-team · Groupe · Contributeur · Au départ']);
    await act(async () => late({ space: 'payments-team', roles: [], decisions: [] }));
    expect(await rows()).toEqual(['checkout-team · Groupe · Contributeur · Au départ']);
  });

  it('stays on the space shown when the one the person works in is known late, and clears the refusal of another space', async () => {
    const api = foundry('checkout-team', 'payments-team');
    const refused = fakeFoundryApi({ ...api, spaceRoles: space => (space === 'payments-team' ? Promise.reject(new FoundryRefusal('no', 'MalformedRequest', [])) : api.spaceRoles(space)) });
    const onRefusal = vi.fn();
    const view = render(<RightsScreen api={refused} labels={labels} onRefusal={onRefusal} />);
    expect(await rows()).toEqual(['checkout-team · Groupe · Contributeur · Au départ']);
    view.rerender(<RightsScreen api={refused} labels={labels} teamSpace="payments-team" onRefusal={onRefusal} />);
    expect(screen.getByRole('combobox', { name: 'Espace' })).toHaveProperty('value', 'checkout-team');
    fireEvent.change(screen.getByRole('combobox', { name: 'Espace' }), { target: { value: 'payments-team' } });
    await waitFor(() => expect(onRefusal).toHaveBeenLastCalledWith(expect.objectContaining({ reason: 'MalformedRequest' })));
    fireEvent.change(screen.getByRole('combobox', { name: 'Espace' }), { target: { value: 'checkout-team' } });
    await waitFor(() => expect(onRefusal).toHaveBeenLastCalledWith(null));
  });

  it('takes one decision at a time, keeps what was typed when Foundry refuses it and writes why', async () => {
    let refuse: (why: Error) => void = () => {};
    mount({ ...foundry('payments-team'), giveRole: () => new Promise((_, reject) => { refuse = reject; }) });
    await holders();
    give('GRP-SEC-AUDIT', 'reader');
    expect(screen.getByRole('button', { name: 'Donner le rôle' })).toHaveProperty('disabled', true);
    expect(screen.getByRole('button', { name: 'Retirer le rôle de payments-team' })).toHaveProperty('disabled', true);
    await act(async () => refuse(new FoundryRefusal('no', 'MalformedRequest', [])));
    expect(screen.getByRole('alert').textContent).toBe('Demande illisible');
    expect(screen.getByRole('textbox')).toHaveProperty('value', 'GRP-SEC-AUDIT');
    expect(screen.getByRole('button', { name: 'Donner le rôle' })).toHaveProperty('disabled', false);
  });

  it('says that nobody has a role once the team\'s own is withdrawn', async () => {
    mount(foundry('payments-team'));
    await holders();
    fireEvent.click(screen.getByRole('button', { name: 'Retirer le rôle de payments-team' }));
    expect(await screen.findByText('Personne n\'a de rôle')).not.toBeNull();
  });

  it('says so when Foundry knows no space', async () => {
    mount({ teamSpaces: async () => ({ spaces: [] }) });
    expect(await screen.findByText('Aucun espace')).not.toBeNull();
    expect(screen.queryByRole('combobox')).toBeNull();
  });

  it('reports to the shell that only an administrator reads the spaces, or their roles', async () => {
    const refusal = async () => { throw new FoundryRefusal('no', 'NotAnAdministrator', []); };
    const spaces = mount({ teamSpaces: refusal });
    await waitFor(() => expect(spaces).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotAnAdministrator' })));
    cleanup();
    const roles = mount({ ...foundry('payments-team'), spaceRoles: refusal });
    await waitFor(() => expect(roles).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotAnAdministrator' })));
    expect(screen.queryByRole('table', { name: 'Qui a un rôle' })).toBeNull();
  });
});

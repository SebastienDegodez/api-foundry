import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiRight, type ApiRights, type JoinRequest, type RoleHolder, type SpaceName, type SpaceRole, type SpaceRoles } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { RightsScreen } from './RightsScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.rights.space': 'Espace', 'ui.rights.back': 'retour aux espaces', 'ui.rights.noSpace': 'Aucun espace', 'ui.rights.holders.title': 'Qui a un rôle', 'ui.rights.nobody': 'Personne n\'a de rôle',
  'ui.rights.kind.group': 'Groupe', 'ui.rights.kind.person': 'Personne', 'ui.rights.role': 'Rôle', 'ui.rights.role.reader': 'Lecteur',
  'ui.rights.role.contributor': 'Contributeur', 'ui.rights.role.administrator': 'Administrateur d\'espace', 'ui.rights.givenBy': '{0}, {1}',
  'ui.rights.atTheStart': 'Au départ', 'ui.rights.roleOf': 'Rôle de {0}', 'ui.rights.withdrawFrom': 'Retirer le rôle de {0}',
  'ui.rights.who': 'Groupe, ou e-mail d\'une personne', 'ui.rights.give': 'Donner le rôle', 'ui.rights.journal.title': 'Journal des droits',
  'ui.rights.journal.line': '{0} : {1} → {2}', 'ui.rights.journal.none': 'Aucun changement', 'ui.rights.noRole': 'aucun',
  'ui.rights.permissions.title': 'Ce que chaque rôle permet', 'ui.rights.right.read': 'Lire', 'ui.rights.right.modify': 'Modifier', 'ui.rights.right.manage': 'Gérer',
  'ui.rights.exception': '{0} : {1}', 'ui.rights.onApi.title': 'Droits sur {0}', 'ui.rights.onApis.title': 'Droits sur une API', 'ui.rights.api': 'API',
  'ui.rights.noApi': 'Aucune API', 'ui.rights.rightOnApi': 'Droit sur cette API', 'ui.rights.why.role': 'Son rôle dans l\'espace', 'ui.rights.why.exception': 'Exception de {0}',
  'ui.rights.withoutRole': 'Compte par un groupe', 'ui.rights.addException': 'Ajouter l\'exception', 'ui.rights.withdrawException': 'Retirer l\'exception de {0} sur {1}',
  'ui.rights.lost.title': 'Exceptions à retirer', 'ui.rights.lost.line': '{0}, {1}', 'ui.rights.journal.onApi': '{0}, {1}',
  'ui.tokens.of.space.title': 'Jetons de l\'espace', 'ui.tokens.revoke.titleOf': 'Révoquer « {0} » de {1}, espace {2}', 'ui.tokens.of.space.none': 'Aucun jeton',
  'ui.refusal.PersonalTokensUnreadable': 'Jetons illisibles', 'ui.refusal.MalformedRequest': 'Demande illisible', 'ui.refusal.NotAnAdministrator': 'Réservé',
  'ui.rights.requests.title': 'Demandes', 'ui.rights.requests.none': 'Aucune demande', 'ui.rights.requests.roleOf': 'Rôle à donner à {0} dans {1}', 'ui.rights.requests.acceptFor': 'Accepter {0} dans {1}',
  'ui.rights.requests.refuseFor': 'Refuser {0} dans {1}', 'ui.rights.requests.accepted': '{0} est {1} de {2}', 'ui.rights.requests.refused': '{0} refusée pour {1}',
  'ui.rights.requests.withoutAdministrator': 'Sans administrateur', 'ui.refusal.JoinRequestNotWaiting': 'N\'attend plus',
  'ui.rights.readOnly': 'Lecture seule dans {0} : il manque « Membres : Gérer »'
};

const known = (spaces: string[], names: SpaceName[] = []) => ({ spaces, manageable: true, names, decisions: [] });

// Foundry as far as the screen goes: the roles of each space, changed by each decision of Thomas on 2026-12-23.
function foundry(...spaces: string[]) {
  const kept = new Map(spaces.map((space): [string, SpaceRoles] => [space, { space, manageable: true, roles: [{ kind: 'group', name: space, role: 'contributor' }], decisions: [] }]));
  const decide = async (space: string, holder: RoleHolder, to: SpaceRole | null) => {
    const before = kept.get(space)!;
    const same = (one: RoleHolder) => one.kind === holder.kind && one.name === holder.name;
    const from = before.roles.find(same)?.role ?? null;
    const others = before.roles.filter(one => !same(one));
    const after: SpaceRoles = {
      space,
      manageable: true,
      roles: to ? [...others, { ...holder, role: to }] : others,
      decisions: [{ ...holder, person: 'Thomas', at: '2026-12-23T10:00:00Z', from, to }, ...before.decisions]
    };
    kept.set(space, after);
    return after;
  };
  return {
    teamSpaces: async () => known(spaces),
    spaceRoles: async (space: string) => kept.get(space)!,
    giveRole: vi.fn((space: string, holder: RoleHolder, role: SpaceRole) => decide(space, holder, role)),
    withdrawRole: vi.fn((space: string, holder: RoleHolder) => decide(space, holder, null))
  };
}

const mount = (overrides: Parameters<typeof fakeFoundryApi>[0], teamSpace = 'payments-team', onRefusal = vi.fn(), onDecided = vi.fn()) => {
  render(<RightsScreen api={fakeFoundryApi(overrides)} labels={labels} teamSpace={teamSpace} onDecided={onDecided} onRefusal={onRefusal} />);
  return onRefusal;
};
const holders = async () => within(await screen.findByRole('table', { name: 'Qui a un rôle' }));
const rows = async () => (await holders()).getAllByRole('row').slice(1).map(row => {
  const [kind, , by] = within(row).getAllByRole('cell').map(cell => cell.textContent);
  return `${within(row).getByRole('rowheader').firstChild?.textContent} · ${kind} · ${(within(row).getByRole('combobox') as HTMLSelectElement).selectedOptions[0]?.text} · ${by}`;
});
const journal = () => within(screen.getByRole('list', { name: 'Journal des droits' })).getAllByRole('listitem').map(line => line.textContent);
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

  it('#914: writes each space with its name, and leads back to the Administration that opened it', async () => {
    const onBack = vi.fn();
    const api = { ...foundry('checkout', 'paiements'), teamSpaces: async () => known(['checkout', 'paiements'], [{ space: 'paiements', name: 'Paiements Europe' }]) };
    const readOnly = { ...api, spaceRoles: async (space: string) => ({ space, manageable: false, roles: [], decisions: [] }) };
    render(<RightsScreen api={fakeFoundryApi(readOnly)} labels={labels} teamSpace="paiements" onBack={onBack} onRefusal={vi.fn()} />);
    expect(await screen.findByText('Lecture seule dans Paiements Europe · paiements : il manque « Membres : Gérer »')).not.toBeNull();
    expect(within(screen.getByRole('combobox', { name: 'Espace' })).getAllByRole('option').map(option => option.textContent)).toEqual(['checkout', 'Paiements Europe · paiements']);
    fireEvent.click(screen.getByRole('link', { name: 'retour aux espaces' }));
    expect(onBack).toHaveBeenCalledOnce();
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

  it('#878: Inès lowers her own role, and changes nothing more', async () => {
    const api = foundry('payments-team');
    const spaceRoles = vi.fn(async (space: string) => ({ ...await api.spaceRoles(space), manageable: api.giveRole.mock.calls.length === 0 }));
    mount({ ...api, spaceRoles });
    await holders();
    give('ines@acme.example', 'contributor');
    expect(await screen.findByText(/^Lecture seule dans payments-team/)).not.toBeNull();
    expect(await rows()).toContain('ines@acme.example · Personne · Contributeur · Thomas, 2026-12-23');
    expect(screen.queryByRole('form')).toBeNull();
  });

  it('#878: Inès leaves the space, and the screen shows another of hers', async () => {
    const api = foundry('checkout-team', 'payments-team');
    mount({ ...api, teamSpaces: async () => known(api.withdrawRole.mock.calls.length ? ['checkout-team'] : ['checkout-team', 'payments-team']) });
    fireEvent.click(await screen.findByRole('button', { name: 'Retirer le rôle de payments-team' }));
    await waitFor(async () => expect(await rows()).toEqual(['checkout-team · Groupe · Contributeur · Au départ']));
    expect(within(screen.getByRole('combobox', { name: 'Espace' })).getAllByRole('option')).toHaveLength(1);
    expect(screen.getByRole('button', { name: 'Retirer le rôle de checkout-team' })).toHaveProperty('disabled', false);
  });

  it('#878: tells the page of each decision Foundry took, which may be about the person themselves, and of no refusal', async () => {
    const api = apiRights(owned());
    const onDecided = vi.fn();
    mount({ ...api, withdrawRole: async () => { throw new FoundryRefusal('no', 'MalformedRequest', []); } }, 'payments-team', vi.fn(), onDecided);
    await whys('acme-payments');
    fireEvent.click(screen.getByRole('button', { name: 'Retirer le rôle de payments-team' }));
    expect(await screen.findByText('Demande illisible')).not.toBeNull();
    expect(onDecided).not.toHaveBeenCalled();
    fireEvent.change(screen.getByRole('combobox', { name: 'Rôle de karim@acme.example' }), { target: { value: 'contributor' } });
    await waitFor(() => expect(onDecided).toHaveBeenCalledTimes(1));
    await waitFor(() => expect(screen.getByRole('combobox', { name: 'Rôle de karim@acme.example' })).toHaveProperty('disabled', false));
    add('karim@acme.example', 'manage');
    await waitFor(() => expect(onDecided).toHaveBeenCalledTimes(2));
  });

  it('shows the decision made even when Foundry no longer answers what may still be done', async () => {
    const api = foundry('payments-team');
    let calls = 0;
    mount({ ...api, teamSpaces: async () => { if (calls++) { throw new Error('unreachable'); } return api.teamSpaces(); } });
    await holders();
    give('karim@acme.example', 'reader');
    await waitFor(async () => expect(await rows()).toContain('karim@acme.example · Personne · Lecteur · Thomas, 2026-12-23'));
  });

  it('reads the roles of the space chosen, and drops what the previous one answers late', async () => {
    let late: (roles: SpaceRoles) => void = () => {};
    const api = foundry('checkout-team', 'payments-team');
    mount({ ...api, spaceRoles: space => (space === 'payments-team' ? new Promise(resolve => { late = resolve; }) : api.spaceRoles(space)) });
    fireEvent.change(await screen.findByRole('combobox', { name: 'Espace' }), { target: { value: 'checkout-team' } });
    expect(await rows()).toEqual(['checkout-team · Groupe · Contributeur · Au départ']);
    await act(async () => late({ space: 'payments-team', manageable: true, roles: [], decisions: [] }));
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
    mount({ teamSpaces: async () => known([]) });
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

// Foundry as far as the rights on single APIs go: Karim reads the space, Lucas's team works in it, and Thomas decides on 2026-12-23.
function apiRights(kept: ApiRights) {
  const decide = async (holder: RoleHolder, api: string, to: ApiRight | null) => {
    const same = (one: RoleHolder & { api: string }) => one.name === holder.name && one.api === api;
    const from = kept.given.find(same)?.right ?? null;
    const trace = { person: 'Thomas', at: '2026-12-23T11:00:00Z' };
    const others = kept.given.filter(one => !same(one));
    kept = {
      ...kept,
      given: to ? [...others, { ...holder, api, right: to, ...trace }] : others,
      decisions: [{ ...holder, api, from, to, ...trace }, ...kept.decisions]
    };
    return kept;
  };
  return {
    ...foundry('payments-team'),
    spaceRoles: async (space: string): Promise<SpaceRoles> => ({
      space, manageable: true, roles: [{ kind: 'group', name: 'payments-team', role: 'contributor' }, { kind: 'person', name: 'karim@acme.example', role: 'reader' }], decisions: []
    }),
    apiRights: async () => kept,
    explainedApiRights: vi.fn(async (space: string, api: string) => {
      const given = (name: string) => kept.given.find(one => one.name === name && one.api === api);
      const karim = given('karim@acme.example');
      const nora = given('nora@acme.example');
      return {
        space, api, rights: [
          { kind: 'group' as const, name: 'payments-team', role: 'contributor' as const, right: 'modify' as const, given: null },
          { kind: 'person' as const, name: 'karim@acme.example', role: 'reader' as const, right: karim?.right ?? 'read' as const, given: karim ?? null },
          ...(nora ? [{ kind: 'person' as const, name: nora.name, role: null, right: nora.right, given: nora }] : [])
        ]
      };
    }),
    giveApiRight: vi.fn((_: string, holder: RoleHolder, api: string, right: ApiRight) => decide(holder, api, right)),
    withdrawApiRight: vi.fn((_: string, holder: RoleHolder, api: string) => decide(holder, api, null))
  };
}

const owned = (over: Partial<ApiRights> = {}): ApiRights => ({ space: 'payments-team', apis: ['acme-payments', 'acme-refunds'], given: [], decisions: [], ...over });
const whys = async (api: string) => within(await screen.findByRole('table', { name: `Droits sur ${api}` })).getAllByRole('row').slice(1).map(row => {
  const [role, right, why] = within(row).getAllByRole('cell').map(cell => cell.textContent);
  return [within(row).getByRole('rowheader').textContent, role, right, why].join(' · ');
});
const add = (who: string, right: ApiRight) => {
  const form = within(screen.getByRole('form', { name: 'Ajouter l\'exception' }));
  fireEvent.change(form.getByRole('textbox'), { target: { value: who } });
  fireEvent.change(form.getByRole('combobox', { name: 'Droit sur cette API' }), { target: { value: right } });
  fireEvent.click(form.getByRole('button', { name: 'Ajouter l\'exception' }));
};
const team = 'payments-team · Contributeur · Modifier · Son rôle dans l\'espace';

describe('the rights on one API (#877)', () => {
  it('AC-01, AC-03: Thomas gives Karim acme-payments alone, and the screen says where each right comes from', async () => {
    const api = apiRights(owned());
    mount(api);
    expect(await whys('acme-payments')).toEqual([team, 'karim@acme.example · Lecteur · Lire · Son rôle dans l\'espace']);
    add('karim@acme.example ', 'manage');
    await waitFor(async () => expect(await whys('acme-payments')).toEqual([team, 'karim@acme.example · Lecteur · Gérer · Exception de Thomas, 2026-12-23']));
    expect(api.giveApiRight).toHaveBeenCalledWith('payments-team', { kind: 'person', name: 'karim@acme.example' }, 'acme-payments', 'manage');
    expect((await holders()).getByRole('row', { name: /^karim@acme.example/ }).textContent).toContain('acme-payments : Gérer');
    expect(journal()).toEqual(['karim@acme.example, acme-payments : aucun → GérerThomas, 2026-12-23']);
    fireEvent.change(screen.getByRole('combobox', { name: 'API' }), { target: { value: 'acme-refunds' } });
    expect(await whys('acme-refunds')).toEqual([team, 'karim@acme.example · Lecteur · Lire · Son rôle dans l\'espace']);
    expect(screen.queryByRole('button', { name: /^Retirer l'exception/ })).toBeNull();
  });

  it('AC-04: Thomas withdraws the exception, and Karim is a reader again', async () => {
    const karim = { kind: 'person', name: 'karim@acme.example', api: 'acme-payments', right: 'modify', person: 'Thomas', at: '2026-12-22T10:00:00Z' } as const;
    const api = apiRights(owned({ given: [karim] }));
    mount(api);
    fireEvent.click(await screen.findByRole('button', { name: 'Retirer l\'exception de karim@acme.example sur acme-payments' }));
    await waitFor(async () => expect(await whys('acme-payments')).toEqual([team, 'karim@acme.example · Lecteur · Lire · Son rôle dans l\'espace']));
    expect(api.withdrawApiRight).toHaveBeenCalledWith('payments-team', { kind: 'person', name: 'karim@acme.example' }, 'acme-payments');
  });

  it('says that someone without a role counts on a group, and that an API gone leaves an exception to withdraw', async () => {
    const nora = { kind: 'person', name: 'nora@acme.example', right: 'manage', person: 'Thomas', at: '2026-12-22T10:00:00Z' } as const;
    mount(apiRights(owned({ given: [{ ...nora, api: 'acme-payments' }, { ...nora, api: 'acme-gone' }] })));
    expect(await whys('acme-payments')).toContain('nora@acme.example · aucunCompte par un groupe · Gérer · Exception de Thomas, 2026-12-22');
    expect(within(screen.getByRole('list', { name: 'Exceptions à retirer' })).getByRole('listitem').textContent).toContain('nora@acme.example, acme-gone : Gérer');
    fireEvent.click(screen.getByRole('button', { name: 'Retirer l\'exception de nora@acme.example sur acme-gone' }));
    await waitFor(() => expect(screen.queryByRole('list', { name: 'Exceptions à retirer' })).toBeNull());
  });

  it('#878, AC-03: Lucas, Contributor, sees every role and right, changes none, and reads which right is missing', async () => {
    const karim = { kind: 'person', name: 'karim@acme.example', api: 'acme-payments', right: 'modify', person: 'Inès', at: '2026-12-22T10:00:00Z' } as const;
    const api = apiRights(owned({ given: [karim, { ...karim, api: 'acme-gone' }] }));
    mount({ ...api, spaceRoles: async space => ({ ...await api.spaceRoles(space), manageable: false }) });
    expect(await whys('acme-payments')).toContain('karim@acme.example · Lecteur · Modifier · Exception de Inès, 2026-12-22');
    const reason = screen.getByText('Lecture seule dans payments-team : il manque « Membres : Gérer »');
    const changes = [...(await holders()).getAllByRole('combobox'), ...screen.getAllByRole('button', { name: /^Retirer/ })];
    expect(changes.map(one => [one.getAttribute('aria-describedby'), (one as HTMLButtonElement).disabled])).toEqual(changes.map(() => [reason.id, true]));
    expect(screen.getAllByRole('button', { name: /^Retirer l'exception/ })).toHaveLength(2);
    expect(screen.queryByRole('form')).toBeNull();
    expect(screen.getByRole('combobox', { name: 'API' })).toHaveProperty('disabled', false);
  });

  it('explains again once a role changes', async () => {
    const api = apiRights(owned());
    mount(api);
    await whys('acme-payments');
    fireEvent.change(screen.getByRole('combobox', { name: 'Rôle de payments-team' }), { target: { value: 'reader' } });
    await waitFor(() => expect(api.explainedApiRights).toHaveBeenCalledTimes(2));
  });

  it('keeps what was typed when Foundry refuses the exception, and writes why', async () => {
    let refuse: (why: Error) => void = () => {};
    mount({ ...apiRights(owned()), giveApiRight: () => new Promise((_, reject) => { refuse = reject; }) });
    await whys('acme-payments');
    add('karim@', 'modify');
    const button = screen.getByRole('button', { name: 'Ajouter l\'exception' });
    expect(button).toHaveProperty('disabled', true);
    await act(async () => refuse(new FoundryRefusal('no', 'MalformedRequest', [])));
    expect(screen.getByRole('alert').textContent).toBe('Demande illisible');
    expect(button).toHaveProperty('disabled', false);
    expect(within(screen.getByRole('form', { name: 'Ajouter l\'exception' })).getByRole('textbox')).toHaveProperty('value', 'karim@');
    fireEvent.change(screen.getByRole('combobox', { name: 'API' }), { target: { value: 'acme-refunds' } });
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('leaves the roles shown when the rights on the APIs are refused, and says so when the space owns no API', async () => {
    const refusal = async () => { throw new FoundryRefusal('no', 'MalformedRequest', []); };
    mount({ ...foundry('payments-team'), apiRights: refusal });
    expect(await rows()).toHaveLength(1);
    expect((await screen.findByRole('alert')).textContent).toBe('Demande illisible');
    expect(screen.getByRole('heading', { name: 'Droits sur une API' })).not.toBeNull();
    cleanup();
    mount(foundry('payments-team'));
    expect(await screen.findByText('Aucune API')).not.toBeNull();
    expect(screen.queryByRole('form', { name: 'Ajouter l\'exception' })).toBeNull();
  });

  it('drops what Foundry answers late about another API or another space', async () => {
    const api = apiRights(owned());
    const late: (() => void)[] = [];
    const slow = (space: string, name: string) => name === 'acme-payments'
      ? new Promise<Awaited<ReturnType<typeof api.explainedApiRights>>>(resolve => late.push(() => resolve({ space, api: name, rights: [] })))
      : api.explainedApiRights(space, name);
    mount({ ...api, explainedApiRights: slow });
    fireEvent.change(await screen.findByRole('combobox', { name: 'API' }), { target: { value: 'acme-refunds' } });
    expect(await whys('acme-refunds')).toHaveLength(2);
    await act(async () => late.forEach(answer => answer()));
    expect(await whys('acme-refunds')).toHaveLength(2);
  });

  it('A6.4: lists the tokens of the space chosen to who administers it, and drops those of the space left', async () => {
    const token = (space: string) => ({ person: 'karim', token: { id: space, name: `poste ${space}`, space, permission: 'reading' as const, expiresOn: '2027-02-11', expired: false, asleep: false, lastUsedAt: null, lastUseUnknown: false, revoked: null } });
    const spaceTokens = vi.fn(async (space: string) => ({ tokens: [token(space)] }));
    mount({ ...foundry('checkout-team', 'payments-team'), spaceTokens });
    const tokens = within(await screen.findByRole('table', { name: 'Jetons de l\'espace' }));
    expect(tokens.getByRole('button', { name: 'Révoquer « poste payments-team » de karim, espace payments-team' })).toBeTruthy();

    fireEvent.change(screen.getByRole('combobox', { name: 'Espace' }), { target: { value: 'checkout-team' } });
    expect(await screen.findByRole('button', { name: 'Révoquer « poste checkout-team » de karim, espace checkout-team' })).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Révoquer « poste payments-team » de karim, espace payments-team' })).toBeNull();
  });

  it('A6.4: asks no token for who only reads the rights, and says in the zone that they cannot be read', async () => {
    const spaceTokens = vi.fn(async () => { throw new FoundryRefusal('sent', 'PersonalTokensUnreadable', []); });
    const kept = foundry('payments-team');
    mount({ ...kept, spaceRoles: async space => ({ ...await kept.spaceRoles(space), manageable: false }), spaceTokens });
    await holders();
    expect(spaceTokens).not.toHaveBeenCalled();
    cleanup();

    mount({ ...kept, spaceTokens });
    const zone = within(await screen.findByRole('region', { name: 'Jetons de l\'espace' }));
    expect(zone.getByRole('alert').textContent).toBe('Jetons illisibles');
    expect(zone.queryByText('Aucun jeton')).toBeNull();
    expect(await rows()).toHaveLength(1);
  });
});

describe('the requests to join a space (#916)', () => {
  const claire: JoinRequest = { id: 'r1', space: 'payments-team', displayName: 'Paiements', person: 'Claire', address: 'claire@acme.example', at: '2026-12-25T10:00:00Z', proposedRole: 'contributor', withoutAdministrator: false };
  const karim: JoinRequest = { ...claire, id: 'r2', space: 'livraison', displayName: null, person: 'Karim', address: 'karim@acme.example', withoutAdministrator: true };
  const requests = async () => within(await screen.findByRole('region', { name: 'Demandes' }));
  const mountRequests = (waiting: JoinRequest[], overrides: Parameters<typeof fakeFoundryApi>[0] = {}, onDecided = vi.fn()) => {
    const left = (id: string) => ({ answerable: true, requests: waiting.filter(one => one.id !== id) });
    const api = {
      ...foundry('payments-team'), joinRequests: vi.fn(async () => ({ answerable: true, requests: waiting })),
      acceptJoinRequest: vi.fn(async (id: string) => left(id)), refuseJoinRequest: vi.fn(async (id: string) => left(id)), ...overrides
    };
    mount(api, 'payments-team', vi.fn(), onDecided);
    return { api, onDecided };
  };

  it('AC-02: shows who asks, for which space and since when, and accepts with the role proposed; the roles are read again', async () => {
    const spaceRoles = vi.fn(foundry('payments-team').spaceRoles);
    const { api, onDecided } = mountRequests([claire, karim], { spaceRoles });
    const zone = await requests();
    expect(zone.getAllByRole('row').slice(1).map(row => row.textContent)).toEqual([
      expect.stringMatching(/^Claireclaire@acme.examplePaiements · payments-team2026-12-25/), expect.stringMatching(/^Karimkarim@acme.examplelivraisonSans administrateur2026-12-25/)
    ]);
    await waitFor(() => expect(spaceRoles).toHaveBeenCalledTimes(1));
    fireEvent.click(zone.getByRole('button', { name: 'Accepter claire@acme.example dans Paiements · payments-team' }));
    expect(await zone.findByText('claire@acme.example est Contributeur de Paiements · payments-team')).not.toBeNull();
    expect(api.acceptJoinRequest).toHaveBeenCalledExactlyOnceWith('r1', 'contributor');
    expect(zone.getAllByRole('row')).toHaveLength(2);
    expect(document.activeElement).toBe(zone.getByRole('heading', { name: 'Demandes' }));
    expect(onDecided).toHaveBeenCalledOnce();
    expect(spaceRoles).toHaveBeenCalledTimes(2);
  });

  it('example 9: a role given directly to who asked takes their request out of the list', async () => {
    const joinRequests = vi.fn(async () => ({ answerable: true, requests: [claire, karim] }));
    mountRequests([claire, karim], { joinRequests });
    const zone = await requests();
    expect(zone.getAllByRole('row')).toHaveLength(3);
    await holders();
    joinRequests.mockResolvedValue({ answerable: true, requests: [karim] });
    give('claire@acme.example', 'contributor');
    await waitFor(() => expect(zone.queryByRole('rowheader', { name: /claire@acme\.example/ })).toBeNull());
    expect(zone.getAllByRole('row')).toHaveLength(2);
  });

  it('reads the requests again after a role changed or withdrawn, keeps them without an answer, and lets no older reading undo an answer', async () => {
    const joinRequests = vi.fn(async () => ({ answerable: true, requests: [claire, karim] }));
    mountRequests([claire, karim], { joinRequests });
    const zone = await requests();
    await holders();
    joinRequests.mockRejectedValueOnce(new Error('down'));
    fireEvent.change(screen.getByRole('combobox', { name: 'Rôle de payments-team' }), { target: { value: 'reader' } });
    await waitFor(() => expect(joinRequests).toHaveBeenCalledTimes(2));
    expect(zone.getAllByRole('row')).toHaveLength(3);
    let late: (read: { answerable: boolean; requests: JoinRequest[] }) => void = () => undefined;
    joinRequests.mockImplementationOnce(() => new Promise(done => { late = done; }));
    await waitFor(() => expect(screen.getByRole('button', { name: 'Retirer le rôle de payments-team' })).toHaveProperty('disabled', false));
    fireEvent.click(screen.getByRole('button', { name: 'Retirer le rôle de payments-team' }));
    await waitFor(() => expect(joinRequests).toHaveBeenCalledTimes(3));
    fireEvent.click(zone.getByRole('button', { name: /^Refuser karim/ }));
    await zone.findByText('karim@acme.example refusée pour livraison');
    await act(async () => late({ answerable: true, requests: [claire, karim] }));
    expect(zone.getAllByRole('row')).toHaveLength(2);
  });

  it('gives the role chosen for that request alone', async () => {
    const { api } = mountRequests([claire, karim]);
    const zone = await requests();
    fireEvent.change(zone.getByRole('combobox', { name: 'Rôle à donner à karim@acme.example dans livraison' }), { target: { value: 'reader' } });
    expect(zone.getByRole('combobox', { name: /claire/ })).toHaveProperty('value', 'contributor');
    fireEvent.click(zone.getByRole('button', { name: 'Accepter karim@acme.example dans livraison' }));
    await zone.findByText('karim@acme.example est Lecteur de livraison');
    expect(api.acceptJoinRequest).toHaveBeenCalledExactlyOnceWith('r2', 'reader');
  });

  it('AC-03: refuses, and says that nothing waits any more', async () => {
    const { api, onDecided } = mountRequests([karim]);
    const zone = await requests();
    fireEvent.click(zone.getByRole('button', { name: 'Refuser karim@acme.example dans livraison' }));
    expect(await zone.findByText('Aucune demande')).not.toBeNull();
    expect(zone.getByText('karim@acme.example refusée pour livraison')).not.toBeNull();
    expect(api.refuseJoinRequest).toHaveBeenCalledExactlyOnceWith('r2');
    expect(onDecided).not.toHaveBeenCalled();
  });

  it('says that another administrator answered first, and reads the requests again', async () => {
    const joinRequests = vi.fn(async () => ({ answerable: true, requests: [claire] }));
    mountRequests([], { joinRequests, acceptJoinRequest: async () => { throw new FoundryRefusal('no', 'JoinRequestNotWaiting', []); } });
    const zone = await requests();
    joinRequests.mockResolvedValue({ answerable: true, requests: [] });
    fireEvent.click(zone.getByRole('button', { name: /^Accepter/ }));
    expect((await zone.findByRole('alert')).textContent).toBe('N\'attend plus');
    await waitFor(() => expect(zone.queryByRole('table')).toBeNull());
  });

  it('shows nothing to who administers no space, and says when they cannot be read', async () => {
    mount(foundry('payments-team'));
    await holders();
    expect(screen.queryByRole('region', { name: 'Demandes' })).toBeNull();
    cleanup();
    mountRequests([], { joinRequests: async () => { throw new FoundryRefusal('no', 'MalformedRequest', []); } });
    expect((await requests()).getByRole('alert').textContent).toBe('Demande illisible');
  });
});

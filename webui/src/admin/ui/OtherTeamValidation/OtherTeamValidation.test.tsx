import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type OtherTeamValidation } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { AdminScreen } from '../AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.claims.others.title': 'Validation par une autre équipe', 'ui.admin.claims.others.active': 'Active', 'ui.admin.claims.others.disabled': 'Désactivée',
  'ui.admin.claims.others.disable': 'Désactiver la validation', 'ui.admin.claims.others.enable': 'Activer la validation', 'ui.admin.claims.others.said.disabled': 'La voilà désactivée',
  'ui.admin.claims.others.said.enabled': 'La voilà activée', 'ui.admin.claims.others.journal': 'Décisions', 'ui.admin.claims.others.journal.enabled': 'Activée',
  'ui.admin.claims.others.journal.disabled': 'Coupée', 'ui.admin.spaces.journal.trace': 'par {0} le {1}', 'ui.refusal.OtherTeamValidationUnreadable': 'Qui valide ne se lit plus'
};
const untouched: OtherTeamValidation = { active: true, decisions: [] };
const disabled: OtherTeamValidation = { active: false, decisions: [{ person: 'Nadia', at: '2027-01-13T12:00:00Z', active: false }, { person: 'Omar', at: 'one day', active: true }] };
const refusing = async () => { throw new FoundryRefusal('x', 'OtherTeamValidationUnreadable'); };

const mount = async (overrides: Parameters<typeof fakeFoundryApi>[0], manageable = true) => {
  const spaces = async () => {
    if (!manageable) {
      throw new FoundryRefusal('x', 'NotAnAdministrator');
    }
    return { spaces: [], manageable, names: [], decisions: [] };
  };
  const page = (api: ReturnType<typeof fakeFoundryApi>) => <AdminScreen api={api} saveFile={vi.fn()} labels={labels} onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />;
  const view = render(page(fakeFoundryApi({ teamSpaces: spaces, ...overrides })));
  await act(async () => undefined);
  return { ...view, over: (other: typeof overrides) => view.rerender(page(fakeFoundryApi({ teamSpaces: spaces, ...other }))) };
};
const zone = () => within(screen.getByRole('group', { name: 'Validation par une autre équipe' }));
const press = (name: string) => act(async () => fireEvent.click(zone().getByRole('button', { name })));

afterEach(cleanup);

describe('the validation by another team in the Administration (A4.7)', () => {
  it('AC-04: Nadia reads that it is active, disables it, and reads who decided', async () => {
    const decide = vi.fn(async () => disabled);
    await mount({ otherTeamValidation: async () => untouched, decideOtherTeamValidation: decide });
    expect(zone().getByRole('button', { name: 'Désactiver la validation', description: 'Active' })).toBeTruthy();
    expect(zone().queryByRole('list')).toBeNull();
    zone().getByRole('button').focus();
    await press('Désactiver la validation');
    expect(decide).toHaveBeenCalledWith(false);
    expect(zone().getByRole('status').textContent).toBe('La voilà désactivée');
    expect(zone().getAllByRole('listitem').map(item => item.textContent)).toEqual(['Coupée par Nadia le 2027-01-13', 'Activée par Omar le one day']);
    expect(document.activeElement).toBe(zone().getByRole('button', { name: 'Activer la validation', description: 'Désactivée' }));
  });

  it('enables it again', async () => {
    const decide = vi.fn(async () => untouched);
    await mount({ otherTeamValidation: async () => disabled, decideOtherTeamValidation: decide });
    await press('Activer la validation');
    expect(decide).toHaveBeenCalledWith(true);
    expect(zone().getByRole('status').textContent).toBe('La voilà activée');
  });

  it('is asked of nobody who does not administer the instance', async () => {
    const read = vi.fn(async () => untouched);
    await mount({ otherTeamValidation: read }, false);
    expect(read).not.toHaveBeenCalled();
    expect(screen.queryByRole('group', { name: 'Validation par une autre équipe' })).toBeNull();
  });

  it('says why it cannot be read, with no button', async () => {
    await mount({ otherTeamValidation: refusing });
    expect(zone().getByRole('alert').textContent).toBe('Qui valide ne se lit plus');
    expect(zone().queryByRole('button')).toBeNull();
  });

  it('reads it again when a decision is refused, and keeps what it showed when it cannot', async () => {
    const read = vi.fn(async () => untouched);
    await mount({ otherTeamValidation: read, decideOtherTeamValidation: refusing });
    read.mockResolvedValueOnce(disabled);
    await press('Désactiver la validation');
    expect(zone().getByRole('alert').textContent).toBe('Qui valide ne se lit plus');
    expect(zone().getByRole('status').textContent).toBe('');
    read.mockRejectedValueOnce(new Error('offline'));
    await press('Activer la validation');
    expect(zone().getByRole('button', { name: 'Activer la validation' })).toBeTruthy();
  });

  it('sends one decision at a time, and drops the answer of a Foundry left for another', async () => {
    let answer: (read: OtherTeamValidation) => void = () => undefined;
    const decide = vi.fn(() => new Promise<OtherTeamValidation>(resolve => { answer = resolve; }));
    const { over } = await mount({ otherTeamValidation: async () => untouched, decideOtherTeamValidation: decide });
    await press('Désactiver la validation');
    await press('Désactiver la validation');
    expect(decide).toHaveBeenCalledOnce();
    over({ otherTeamValidation: async () => untouched });
    await act(async () => answer(disabled));
    expect(zone().getByRole('button', { name: 'Désactiver la validation' })).toBeTruthy();
  });
});

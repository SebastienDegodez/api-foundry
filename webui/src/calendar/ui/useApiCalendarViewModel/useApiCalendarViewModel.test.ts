import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiCalendar, type TeamMigrations } from '../../../shared/kernel/foundry';
import { anApiCalendar, fakeFoundryApi, someTeamMigrations } from '../../../testing/fakeFoundryApi';
import { useApiCalendarViewModel, type ApiCalendarViewModelInput } from './useApiCalendarViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.manage.missing': 'Il vous manque « API : Gérer » dans {0}',
  'ui.calendar.available': '{0} disponible sur le mock depuis le {1}',
  'ui.calendar.notAvailable': '{0} pas encore disponible sur le mock',
  'ui.calendar.servedUntil': '{0} servie jusqu\'au {1}',
  'ui.calendar.noServiceEnd': '{0} : aucune date de fin de service annoncée',
  'ui.calendar.owner': 'Seule {0} fixe cette date ; les équipes consommatrices la lisent ici.',
  'ui.calendar.migrations.count': '{0} / {1} équipes migrées',
  'ui.calendar.verified': 'vérifié le {0} à {1}'
};

const notAnnounced = anApiCalendar({ oldVersion: { version: '2.4.1', servedUntil: null, changedBy: null, changedAt: null } });

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, today = '2027-01-13') {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ apiCalendar: async () => notAnnounced, ...overrides });
  const hook = renderHook((props: Partial<ApiCalendarViewModelInput>) =>
    useApiCalendarViewModel({ api, name: 'acme-payments', labels, onRefusal, today: () => today, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal };
}

describe('useApiCalendarViewModel', () => {
  it('shows nothing until Foundry answers, nor for an API without comparison', async () => {
    const waiting = setup({ apiCalendar: () => new Promise(() => {}) });
    expect(waiting.result.current.shown).toBe(false);
    waiting.unmount();
    const apiCalendar = vi.fn(async () => anApiCalendar({ newVersion: null, oldVersion: null }));
    const none = setup({ apiCalendar });
    await waitFor(() => expect(apiCalendar).toHaveBeenCalledWith('acme-payments'));
    await act(async () => {});
    expect([none.result.current.shown, none.result.current.form]).toEqual([false, null]);
    none.unmount();
  });

  it('gives the owner team the day to fix, from today, and announces it for the old version (AC-03)', async () => {
    const announceServiceEnd = vi.fn(async () => anApiCalendar({ oldVersion: { version: '2.4.1', servedUntil: '2027-06-30', changedBy: 'payments-team', changedAt: '2027-01-13T09:00:00Z' } }));
    const hook = setup({ announceServiceEnd });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect(hook.result.current.form).toEqual({
      owner: 'Seule payments-team fixe cette date ; les équipes consommatrices la lisent ici.', day: '', min: '2027-01-13', canSave: false, busy: false, missingRight: null
    });
    act(() => hook.result.current.edit('2027-06-30'));
    expect(hook.result.current.form?.canSave).toBe(true);
    act(() => hook.result.current.save());
    await waitFor(() => expect(hook.result.current.lines?.serviceEnd).toBe('v2.4.1 servie jusqu\'au 2027-06-30'));
    expect(announceServiceEnd).toHaveBeenCalledWith('acme-payments', '2.4.1', '2027-06-30');
    expect([hook.result.current.form?.day, hook.result.current.form?.canSave]).toEqual(['2027-06-30', false]);
    hook.unmount();
  });

  it('cannot save a day already passed (Q2)', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    act(() => hook.result.current.edit('2027-01-12'));
    expect(hook.result.current.form?.canSave).toBe(false);
    hook.unmount();
  });

  it('names the right missing to a member of the owner team who does not manage its APIs, and sends nothing (#876, AC-02)', async () => {
    const announceServiceEnd = vi.fn(async () => notAnnounced);
    const hook = setup({ apiCalendar: async () => anApiCalendar({ team: null, missingRightIn: 'payments-team' }), announceServiceEnd });
    await waitFor(() => expect(hook.result.current.form?.missingRight).toBe('Il vous manque « API : Gérer » dans payments-team'));
    expect(hook.result.current.form?.owner).toBe('Seule payments-team fixe cette date ; les équipes consommatrices la lisent ici.');
    act(() => hook.result.current.edit('2027-08-31'));
    expect(hook.result.current.form?.canSave).toBe(false);
    act(() => hook.result.current.save());
    expect(announceServiceEnd).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('lets anyone else only read the panel (AC-04), and the owner team no longer move a day passed', async () => {
    const reader = setup({ apiCalendar: async () => anApiCalendar({ team: null }) });
    await waitFor(() => expect(reader.result.current.shown).toBe(true));
    expect(reader.result.current.form).toBeNull();
    reader.unmount();
    const passed = setup({ apiCalendar: async () => anApiCalendar() }, '2027-08-01');
    await waitFor(() => expect(passed.result.current.shown).toBe(true));
    expect(passed.result.current.form).toBeNull();
    passed.unmount();
  });

  it('tells a refusal to the shell and keeps the day typed', async () => {
    const refusal = new FoundryRefusal('Forbidden', 'ServiceEndReservedToOwnerTeam', ['acme-payments']);
    const hook = setup({ announceServiceEnd: async () => { throw refusal; } });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    act(() => hook.result.current.edit('2027-09-30'));
    act(() => hook.result.current.save());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenLastCalledWith(expect.objectContaining({ reason: 'ServiceEndReservedToOwnerTeam' })));
    expect([hook.result.current.form?.day, hook.result.current.form?.busy]).toEqual(['2027-09-30', false]);
    hook.unmount();
  });

  it('drops an answer that arrives after another API is opened', async () => {
    let answer!: (calendar: ApiCalendar) => void;
    const first = new Promise<ApiCalendar>(resolve => { answer = resolve; });
    const hook = setup({ apiCalendar: name => (name === 'acme-payments' ? first : Promise.resolve(anApiCalendar({ newVersion: null, oldVersion: null }))) });
    hook.rerender({ name: 'acme-orders' });
    await act(async () => answer(anApiCalendar()));
    expect(hook.result.current.shown).toBe(false);
    hook.unmount();
  });

  it('reads the teams migrated beside the panel, and keeps the panel when they cannot be read', async () => {
    const teamMigrations = vi.fn(async () => someTeamMigrations({ verifiedAt: new Date(2026, 11, 9, 10, 20).toISOString() }));
    const hook = setup({ teamMigrations });
    await waitFor(() => expect(hook.result.current.migrations?.count).toBe('2 / 5 équipes migrées · vérifié le 2026-12-09 à 10:20'));
    expect(teamMigrations).toHaveBeenCalledWith('acme-payments');
    hook.unmount();
    const failing = setup({ teamMigrations: async () => { throw new FoundryRefusal('Unavailable', 'CatalogueMicrocksUnavailable'); } });
    await waitFor(() => expect(failing.result.current.shown).toBe(true));
    expect([failing.result.current.migrations, failing.onRefusal.mock.calls.length]).toEqual([null, 0]);
    failing.unmount();
  });

  it('drops teams migrated that arrive after another API is opened', async () => {
    let answer!: (migrations: TeamMigrations) => void;
    const first = new Promise<TeamMigrations>(resolve => { answer = resolve; });
    const hook = setup({ teamMigrations: name => (name === 'acme-payments' ? first : new Promise(() => {})) });
    hook.rerender({ name: 'acme-orders' });
    await act(async () => answer(someTeamMigrations()));
    expect(hook.result.current.migrations).toBeNull();
    hook.unmount();
  });
});

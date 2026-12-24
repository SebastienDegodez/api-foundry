import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ApiCalendarViewModel } from '../useApiCalendarViewModel/useApiCalendarViewModel';
import { ApiCalendarView } from './ApiCalendarView';

const viewModel = (overrides: Partial<ApiCalendarViewModel> = {}): ApiCalendarViewModel => ({
  label: key => `[${key}]`,
  shown: true,
  lines: {
    availability: 'v3.0.0 disponible sur le mock depuis le 2027-01-12',
    available: true,
    serviceEnd: 'v2.4.1 servie jusqu\'au 2027-07-31',
    changed: 'modifiée le 2027-03-02 par payments-team',
    verified: 'vérifié le 2027-03-02 à 09:00',
    stale: null
  },
  migrations: null,
  form: null,
  edit: vi.fn(),
  save: vi.fn(),
  ...overrides
});

const form = { owner: 'Seule payments-team fixe cette date.', day: '2027-07-31', min: '2027-03-02', canSave: true, busy: false, missingRight: null };

afterEach(cleanup);

describe('ApiCalendarView', () => {
  it('writes the availability of the new version, the day the old one is served until, who changed it, and when it was verified', () => {
    const { container } = render(<ApiCalendarView viewModel={viewModel()} />);
    expect(container.querySelector('section#api-calendar h2')?.textContent).toBe('[ui.calendar.title]');
    expect(container.querySelector('.verified')?.textContent).toBe('vérifié le 2027-03-02 à 09:00');
    expect(container.querySelector('.availability.available dd')?.textContent).toBe('v3.0.0 disponible sur le mock depuis le 2027-01-12');
    expect(container.querySelector('.service-end dd')?.textContent).toBe('v2.4.1 servie jusqu\'au 2027-07-31modifiée le 2027-03-02 par payments-team');
    expect(container.querySelector('form')).toBeNull();
  });

  it('says the panel is stale beside its verification date', () => {
    const vm = viewModel();
    const { container } = render(<ApiCalendarView viewModel={{ ...vm, lines: { ...vm.lines!, stale: 'ancienne' } }} />);
    expect([container.querySelector('.verified')?.textContent, container.querySelector('.verified .stale')?.textContent])
      .toEqual(['vérifié le 2027-03-02 à 09:00 · ancienne', 'ancienne']);
  });

  it('gives the owner team the day to move, from today, and saves it', () => {
    const vm = viewModel({ form });
    const { getByLabelText, getByText } = render(<ApiCalendarView viewModel={vm} />);
    const day = getByLabelText('[ui.calendar.date]') as HTMLInputElement;
    expect([day.type, day.value, day.min]).toEqual(['date', '2027-07-31', '2027-03-02']);
    fireEvent.change(day, { target: { value: '2027-08-31' } });
    fireEvent.click(getByText('[ui.calendar.save]'));
    expect([(vm.edit as ReturnType<typeof vi.fn>).mock.calls, (vm.save as ReturnType<typeof vi.fn>).mock.calls]).toEqual([[['2027-08-31']], [[]]]);
    expect(getByText('Seule payments-team fixe cette date.')).toBeTruthy();
  });

  it('shows a member who does not manage the API the day and the action, disabled and described by the right missing (#876, AC-02)', () => {
    render(<ApiCalendarView viewModel={viewModel({ form: { ...form, canSave: false, missingRight: 'Il vous manque « API : Gérer »' } })} />);
    const described = [screen.getByLabelText('[ui.calendar.date]'), screen.getByRole('button', { name: '[ui.calendar.save]', description: 'Il vous manque « API : Gérer »' })];
    expect(described.map(control => (control as HTMLInputElement | HTMLButtonElement).disabled)).toEqual([true, true]);
  });

  it('cannot save a day that cannot be announced', () => {
    const { getByText } = render(<ApiCalendarView viewModel={viewModel({ form: { ...form, canSave: false } })} />);
    expect((getByText('[ui.calendar.save]') as HTMLButtonElement).disabled).toBe(true);
  });

  it('writes nothing at all while it is not shown', () => {
    expect(render(<ApiCalendarView viewModel={viewModel({ shown: false, lines: null })} />).container.innerHTML).toBe('');
  });

  it('counts the teams migrated and lists, for the owner team, the teams remaining with their calls and those subscribed without traffic', () => {
    const { getByText, getByRole } = render(<ApiCalendarView viewModel={viewModel({ migrations: {
      count: '2 / 5 équipes migrées · vérifié le 2026-12-09 à 10:20',
      remaining: [{ team: 'fraud-team', services: ['fraud-service : 12 appels sur v2.4.1 · 30 appels sur v3.0.0'] }],
      silent: ['qa-team · abonnée, pas de trafic vu']
    } })} />);
    expect(getByRole('heading', { name: '[ui.calendar.migrations.title]' })).toBeTruthy();
    expect(getByText('2 / 5 équipes migrées · vérifié le 2026-12-09 à 10:20')).toBeTruthy();
    const remaining = getByRole('list', { name: '[ui.calendar.migrations.remaining]' });
    expect(remaining.textContent).toBe('fraud-teamfraud-service : 12 appels sur v2.4.1 · 30 appels sur v3.0.0');
    expect(getByText('qa-team · abonnée, pas de trafic vu')).toBeTruthy();
  });

  it('names no team for anyone but the owner team', () => {
    const { getByText, queryByRole } = render(<ApiCalendarView viewModel={viewModel({ migrations: {
      count: '2 / 5 équipes migrées · vérifié le 2026-12-09 à 10:20', remaining: null, silent: []
    } })} />);
    expect(getByText('2 / 5 équipes migrées · vérifié le 2026-12-09 à 10:20')).toBeTruthy();
    expect(queryByRole('list')).toBeNull();
    expect(queryByRole('heading', { name: '[ui.calendar.migrations.remaining]' })).toBeNull();
  });
});

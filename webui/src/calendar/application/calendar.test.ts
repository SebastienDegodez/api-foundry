import { describe, expect, it } from 'vitest';
import { anApiCalendar, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { announceable, announceServiceEnd, calendarLines, dayOf, movable, readApiCalendar } from './calendar';

// The French labels of the panel, word for word as the message file writes them.
const french = {
  'ui.calendar.available': '{0} disponible sur le mock depuis le {1}',
  'ui.calendar.notAvailable': '{0} pas encore disponible sur le mock',
  'ui.calendar.verified': 'vérifié le {0} à {1}',
  'ui.calendar.stale': 'ancienne',
  'ui.calendar.servedUntil': '{0} servie jusqu\'au {1}',
  'ui.calendar.noServiceEnd': '{0} : aucune date de fin de service annoncée',
  'ui.calendar.changed': 'modifiée le {0} par {1}'
};

const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

describe('calendar', () => {
  it('writes since when the new version is available on the mock and when the portal verified it (AC-01)', () => {
    const lines = calendarLines(french, anApiCalendar({
      newVersion: { version: '3.0.0', availableSince: local(2027, 1, 12, 10, 50) }, verifiedAt: local(2027, 1, 12, 10, 50)
    }));
    expect([lines?.availability, lines?.available, lines?.verified, lines?.stale])
      .toEqual(['v3.0.0 disponible sur le mock depuis le 2027-01-12', true, 'vérifié le 2027-01-12 à 10:50', null]);
  });

  it('writes that the new version is not yet available on the mock, without a date (AC-02)', () => {
    const lines = calendarLines(french, anApiCalendar({ newVersion: { version: '3.0.0', availableSince: null }, verifiedAt: local(2027, 1, 10, 9, 20) }));
    expect([lines?.availability, lines?.available, lines?.verified]).toEqual(['v3.0.0 pas encore disponible sur le mock', false, 'vérifié le 2027-01-10 à 09:20']);
  });

  it('writes until when the old version is served, on which day and by which team the date was changed (AC-03)', () => {
    const lines = calendarLines(french, anApiCalendar({
      oldVersion: { version: '2.4.1', servedUntil: '2027-07-31', changedBy: 'payments-team', changedAt: local(2027, 3, 2, 9, 0) }
    }));
    expect([lines?.serviceEnd, lines?.changed]).toEqual(['v2.4.1 servie jusqu\'au 2027-07-31', 'modifiée le 2027-03-02 par payments-team']);
  });

  it('writes that no end of service is announced yet', () => {
    const lines = calendarLines(french, anApiCalendar({ oldVersion: { version: '2.4.1', servedUntil: null, changedBy: null, changedAt: null } }));
    expect([lines?.serviceEnd, lines?.changed]).toEqual(['v2.4.1 : aucune date de fin de service annoncée', null]);
  });

  it('keeps what it knows with its verification date and says it is stale once over the threshold (AC-05)', () => {
    const lines = calendarLines(french, anApiCalendar({
      newVersion: { version: '3.0.0', availableSince: local(2027, 1, 12, 10, 50) }, verifiedAt: local(2027, 1, 12, 10, 50), stale: true
    }));
    expect([lines?.availability, lines?.verified, lines?.stale])
      .toEqual(['v3.0.0 disponible sur le mock depuis le 2027-01-12', 'vérifié le 2027-01-12 à 10:50', 'ancienne']);
  });

  it('writes no line while the API has no comparison', () => {
    expect(calendarLines(french, anApiCalendar({ newVersion: null, oldVersion: null }))).toBeNull();
  });

  it.each([['2027-07-31', '2027-03-02', true], ['2027-03-02', '2027-03-02', true], ['2027-03-01', '2027-03-02', false], ['', '2027-03-02', false], ['31/07/2027', '2027-03-02', false]])(
    'announces a day %j on %s only when it is today or later (Q2)', (day, today, expected) => {
      expect(announceable(day, today)).toBe(expected);
    });

  it('lets the owner team move a day not passed only, and no one else (Q2, AC-04)', () => {
    expect(movable(anApiCalendar(), '2027-03-02')).toBe(true);
    expect(movable(anApiCalendar(), '2027-08-01')).toBe(false);
    expect(movable(anApiCalendar({ oldVersion: { version: '2.4.1', servedUntil: null, changedBy: null, changedAt: null } }), '2027-08-01')).toBe(true);
    expect(movable(anApiCalendar({ team: null }), '2027-03-02')).toBe(false);
    expect(movable(anApiCalendar({ newVersion: null, oldVersion: null }), '2027-03-02')).toBe(false);
  });

  it('writes the day of an instant in UTC, as Foundry judges it, whatever the time zone of the person', () => {
    expect(dayOf(new Date('2027-01-13T23:59:00Z'))).toBe('2027-01-13');
    expect(dayOf(new Date('2027-01-13T20:30:00-05:00'))).toBe('2027-01-14');
    expect(dayOf(new Date('2027-01-14T00:30:00+02:00'))).toBe('2027-01-13');
  });

  it('reads the panel and announces a day through the gateway', async () => {
    const asked: unknown[] = [];
    const api = fakeFoundryApi({
      apiCalendar: async name => (asked.push(['read', name]), anApiCalendar()),
      announceServiceEnd: async (...args) => (asked.push(['announce', ...args]), anApiCalendar())
    });
    await readApiCalendar(api, 'acme-payments');
    await announceServiceEnd(api, 'acme-payments', '2.4.1', '2027-07-31');
    expect(asked).toEqual([['read', 'acme-payments'], ['announce', 'acme-payments', '2.4.1', '2027-07-31']]);
  });
});

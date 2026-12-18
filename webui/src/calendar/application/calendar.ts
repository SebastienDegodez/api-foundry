// The « Calendrier » panel of an API (EP-003-S10, NFR-03) as use cases and pure functions: since when the new version is
// available on the mock, until when the old one stays served, who fixed that day and when, and when the portal verified
// it. Foundry dates the availability and keeps each announcement; the page only writes what it answers.
import type { ApiCalendar } from '../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import { dayAndTime, versionText } from '../../shared/kernel/written';
import type { CalendarGateway } from './CalendarGateway';

export type CalendarLines = {
  // « v3.0.0 disponible sur le mock depuis le 2027-01-12 », or « v3.0.0 pas encore disponible sur le mock ».
  availability: string;
  available: boolean;
  // « v2.4.1 servie jusqu'au 2027-07-31 », or « v2.4.1 : aucune date de fin de service annoncée ».
  serviceEnd: string;
  // « modifiée le 2027-03-02 par payments-team », once a day was announced.
  changed: string | null;
  // « vérifié le 2027-01-12 à 10:50 », none before the first pass.
  verified: string | null;
  // « ancienne », when that verification is older than the threshold of the instance (Q1).
  stale: string | null;
};

// The panel of an API: none of its lines while it has no comparison.
export function readApiCalendar(gateway: CalendarGateway, name: string): Promise<ApiCalendar> {
  return gateway.apiCalendar(name);
}

// Fixes or moves the day until which the old version stays served: only its owner team may, Foundry refuses anyone else.
export function announceServiceEnd(gateway: CalendarGateway, name: string, version: string, servedUntil: string): Promise<ApiCalendar> {
  return gateway.announceServiceEnd(name, version, servedUntil);
}

const twoDigits = (value: number) => String(value).padStart(2, '0');

// The day of an instant in the person's time zone, « 2027-01-13 ».
export function dayOf(at: Date): string {
  return `${at.getFullYear()}-${twoDigits(at.getMonth() + 1)}-${twoDigits(at.getDate())}`;
}

// Whether a day can be announced (Q2): a day written « 2027-07-31 », today or later; a day already passed cannot.
export function announceable(day: string, today: string): boolean {
  return /^\d{4}-\d{2}-\d{2}$/.test(day) && day >= today;
}

// Whether the owner team may still move the day: none announced yet, or one not passed (Q2).
export function movable(calendar: ApiCalendar, today: string): boolean {
  const servedUntil = calendar.oldVersion?.servedUntil ?? null;
  return calendar.team !== null && calendar.oldVersion !== null && (servedUntil === null || servedUntil >= today);
}

// The lines of the panel, none while the API has no comparison.
export function calendarLines(labels: Labels, calendar: ApiCalendar): CalendarLines | null {
  const { newVersion, oldVersion } = calendar;
  if (newVersion === null || oldVersion === null) {
    return null;
  }
  const proposed = versionText(newVersion.version);
  const current = versionText(oldVersion.version);
  const since = dayAndTime(newVersion.availableSince)?.[0];
  const changedOn = dayAndTime(oldVersion.changedAt)?.[0];
  const verified = dayAndTime(calendar.verifiedAt);
  return {
    availability: since ? labelOf(labels, 'ui.calendar.available', proposed, since) : labelOf(labels, 'ui.calendar.notAvailable', proposed),
    available: since !== undefined,
    serviceEnd: oldVersion.servedUntil
      ? labelOf(labels, 'ui.calendar.servedUntil', current, oldVersion.servedUntil)
      : labelOf(labels, 'ui.calendar.noServiceEnd', current),
    changed: changedOn && oldVersion.changedBy ? labelOf(labels, 'ui.calendar.changed', changedOn, oldVersion.changedBy) : null,
    verified: verified && labelOf(labels, 'ui.calendar.verified', verified[0], verified[1]),
    stale: calendar.stale ? labelOf(labels, 'ui.calendar.stale') : null
  };
}

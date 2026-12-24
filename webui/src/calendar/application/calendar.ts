// The « Calendrier » panel of an API (EP-003-S10, NFR-03) as use cases and pure functions: since when the new version is
// available on the mock, until when the old one stays served, who fixed that day and when, and when the portal verified
// it. Foundry dates the availability and keeps each announcement; the page only writes what it answers.
import type { ApiCalendar, ServiceCalls, TeamMigrations } from '../../shared/kernel/foundry';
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

export type MigrationLines = {
  // « 2 / 5 équipes migrées · vérifié le 2026-12-09 à 10:20 ».
  count: string;
  // For the owner team only: each team remaining and its services, « billing-service : 870 appels sur v2.4.1 ».
  remaining: { team: string; services: string[] }[] | null;
  // For the owner team, « qa-team · abonnée, pas de trafic vu »; for anyone else, « 1 équipe(s) abonnée(s), pas de trafic
  // vu »; none without such a team.
  silent: string[];
};

// The panel of an API: none of its lines while it has no comparison.
export function readApiCalendar(gateway: CalendarGateway, name: string): Promise<ApiCalendar> {
  return gateway.apiCalendar(name);
}

// The teams migrated to the new version of an API: the teams remaining named for its owner team only.
export function readTeamMigrations(gateway: CalendarGateway, name: string): Promise<TeamMigrations> {
  return gateway.teamMigrations(name);
}

// Fixes or moves the day until which the old version stays served: only its owner team may, Foundry refuses anyone else.
export function announceServiceEnd(gateway: CalendarGateway, name: string, version: string, servedUntil: string): Promise<ApiCalendar> {
  return gateway.announceServiceEnd(name, version, servedUntil);
}

// The day of an instant in UTC, « 2027-01-13 »: the day Foundry judges an announcement against, whatever the time zone of
// the person.
export function dayOf(at: Date): string {
  return at.toISOString().slice(0, 10);
}

// Whether a day can be announced (Q2): a day written « 2027-07-31 », today or later; a day already passed cannot.
export function announceable(day: string, today: string): boolean {
  return /^\d{4}-\d{2}-\d{2}$/.test(day) && day >= today;
}

// Whether the day may still move, for a member of the owner team: none announced yet, or one not passed (Q2). One who misses
// the right « API: Manage » is shown the action, disabled.
export function movable(calendar: ApiCalendar, today: string): boolean {
  const servedUntil = calendar.oldVersion?.servedUntil ?? null;
  return (calendar.team ?? calendar.missingRightIn) !== null && calendar.oldVersion !== null && (servedUntil === null || servedUntil >= today);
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

// The lines of the teams migrated, none without comparison or before the first count. Calls of a version none of them made
// are not written: « 870 appels sur v2.4.1 », « 12 appels sur v2.4.1 · 30 appels sur v3.0.0 ».
export function migrationLines(labels: Labels, migrations: TeamMigrations): MigrationLines | null {
  const { oldVersion, newVersion } = migrations;
  const verified = dayAndTime(migrations.verifiedAt);
  if (oldVersion === null || newVersion === null || verified === null) {
    return null;
  }
  const calls = (service: ServiceCalls) => [[service.oldCalls, oldVersion], [service.newCalls, newVersion]] as const;
  const written = (service: ServiceCalls) => calls(service)
    .filter(([count]) => count > 0)
    .map(([count, version]) => labelOf(labels, 'ui.calendar.migrations.calls', count, versionText(version)))
    .join(' · ');
  const silentTeams = migrations.silentTeams?.map(team => `${team} · ${labelOf(labels, 'ui.calendar.migrations.silent')}`);
  const silentCount = migrations.silent > 0 ? [labelOf(labels, 'ui.calendar.migrations.silentCount', migrations.silent)] : [];
  return {
    count: `${labelOf(labels, 'ui.calendar.migrations.count', migrations.migrated, migrations.total)} · ${labelOf(labels, 'ui.calendar.verified', verified[0], verified[1])}`,
    remaining: migrations.remaining?.map(team => ({ team: team.team, services: team.services.map(service => `${service.service} : ${written(service)}`) })) ?? null,
    silent: silentTeams ?? silentCount
  };
}

import type { ApiCalendar, TeamMigrations } from '../../shared/kernel/foundry';

// What the « Calendrier » panel of an API asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface CalendarGateway {
  // The panel as the last pass of the projection kept it, with the owner team of the person, none when they belong to none.
  apiCalendar(name: string): Promise<ApiCalendar>;
  // The day until which the old version stays served, fixed or moved by its owner team: answers the panel as it now is.
  announceServiceEnd(name: string, version: string, servedUntil: string): Promise<ApiCalendar>;
  // The teams migrated to the new version, counted at a pass; the teams remaining named for the owner team only.
  teamMigrations(name: string): Promise<TeamMigrations>;
}

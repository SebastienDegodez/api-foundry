// The ViewModel of the « Calendrier » panel of an API (EP-003-S10, NFR-03), under its « Changements » page: since when the
// new version is available on the mock, until when the old one stays served, who changed that day and when, when the
// portal verified it and whether that is stale, the teams migrated to the new version (EP-003-S11), named for the owner
// team only; for its owner team only, the day to fix or move. Foundry refuses anyone
// else « réservé à l'équipe propriétaire », a refusal the shell shows; an answer is dropped when it is no longer the one
// asked for (another API, a new gateway, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ApiCalendar, TeamMigrations } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { CalendarGateway } from '../../application/CalendarGateway';
import { announceable, announceServiceEnd, calendarLines, dayOf, migrationLines, movable, readApiCalendar, readTeamMigrations, type CalendarLines, type MigrationLines } from '../../application/calendar';

export type ApiCalendarViewModelInput = {
  api: CalendarGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Today, in the person's time zone; the clock of the browser unless a test fixes it.
  today?: () => string;
};

export type ServiceEndForm = {
  // « Seule payments-team fixe cette date ; les équipes consommatrices la lisent ici. »
  owner: string;
  // The day as the owner team types it, prefilled with the day announced.
  day: string;
  // The first day it may choose: today in UTC, as Foundry judges it (Q2).
  min: string;
  canSave: boolean;
  busy: boolean;
  // Why a member of the owner team who does not manage its APIs cannot change it; null when they may.
  missingRight: string | null;
};

export type ApiCalendarViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Shown once read, while the API has a comparison.
  shown: boolean;
  lines: CalendarLines | null;
  // The teams migrated, once counted; read on their own, so that a failure leaves the rest of the panel shown.
  migrations: MigrationLines | null;
  // For the owner team only, while the day is not passed; disabled for a member who does not manage its APIs.
  form: ServiceEndForm | null;
  edit: (day: string) => void;
  save: () => void;
};

const utcToday = () => dayOf(new Date());

export function useApiCalendarViewModel({ api, name, labels, onRefusal, today = utcToday }: ApiCalendarViewModelInput): ApiCalendarViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [calendar, setCalendar] = useState<ApiCalendar | null>(null);
  const [migrations, setMigrations] = useState<TeamMigrations | null>(null);
  const [draft, setDraft] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setCalendar(null);
    setDraft(null);
    setBusy(false);
    readApiCalendar(api, name).then(read => {
      if (thisReading === reading.current) {
        setCalendar(read);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    setMigrations(null);
    readTeamMigrations(api, name).then(read => {
      if (thisReading === reading.current) {
        setMigrations(read);
      }
    }, () => undefined);
    return () => {
      reading.current++;
    };
  }, [api, name]);

  const lines = calendar && calendarLines(labels, calendar);
  const day = draft ?? calendar?.oldVersion?.servedUntil ?? '';
  const now = today();
  const form = calendar && lines && movable(calendar, now)
    ? {
      owner: label('ui.calendar.owner', calendar.team ?? calendar.missingRightIn),
      day,
      min: now,
      canSave: calendar.team !== null && !busy && announceable(day, now) && day !== calendar.oldVersion?.servedUntil,
      busy,
      missingRight: calendar.missingRightIn && label('ui.manage.missing', calendar.missingRightIn)
    }
    : null;

  return {
    label,
    shown: lines !== null,
    lines,
    migrations: migrations && migrationLines(labels, migrations),
    form,
    edit: setDraft,
    save: () => {
      const version = calendar?.oldVersion?.version;
      if (!form?.canSave || !version) {
        return;
      }
      const thisReading = reading.current;
      setBusy(true);
      onRefusal(null);
      announceServiceEnd(api, name, version, day).then(answer => {
        if (thisReading === reading.current) {
          setCalendar(answer);
          setDraft(null);
          setBusy(false);
        }
      }, error => {
        if (thisReading === reading.current) {
          setBusy(false);
          reportRefusal(refusalOf(error));
        }
      });
    }
  };
}

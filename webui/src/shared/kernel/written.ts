// How the portal writes a version, a date and an age, the same on every page of the catalogue (FR-101, FR-301, NFR-03).
import type { Label } from './labels';

// The version as Microcks names it, written « v2.3.0 » when it starts with a digit.
export function versionText(version: string): string {
  return /^\d/.test(version) ? `v${version}` : version;
}

// 1240 as « 1 240 »: the thousands set apart by a narrow space, as the Markdown of the pages writes them.
export function groupedText(count: number): string {
  return String(count).replace(/\B(?=(\d{3})+(?!\d))/g, '\u202F');
}

const twoDigits = (value: number) => String(value).padStart(2, '0');

// The day and the time of an instant in the person's time zone, « 2026-12-09 » and « 10:12 »; none without a readable one.
export function dayAndTime(instant: string | null | undefined): [string, string] | null {
  const at = new Date(instant ?? '');
  if (!instant || Number.isNaN(at.getTime())) {
    return null;
  }
  return [`${at.getFullYear()}-${twoDigits(at.getMonth() + 1)}-${twoDigits(at.getDate())}`, `${twoDigits(at.getHours())}:${twoDigits(at.getMinutes())}`];
}

// The day of an instant in UTC, « 2026-12-09 », as the Markdown of the pages writes it whoever reads it; none without a readable one.
export function dayInUtc(instant: string | null | undefined): string | null {
  const at = new Date(instant ?? '');
  return !instant || Number.isNaN(at.getTime()) ? null : at.toISOString().slice(0, 10);
}

const MINUTES_A_DAY = 24 * 60;

// How long ago something was verified or counted, in the two largest units that follow each other, a zero one left out:
// « 8 min », « 7 j », « 7 j 1 h », « 1 h 5 min ».
export function ageText(label: Label, ageMinutes: number): string {
  const units: [number, string][] = [
    [Math.floor(ageMinutes / MINUTES_A_DAY), 'ui.catalogue.age.days'],
    [Math.floor((ageMinutes % MINUTES_A_DAY) / 60), 'ui.catalogue.age.hours'],
    [ageMinutes % 60, 'ui.catalogue.age.minutes']
  ];
  const largest = units.findIndex(([count]) => count > 0);
  if (largest < 0) {
    return label('ui.catalogue.age.minutes', 0);
  }
  return units.slice(largest, largest + 2).filter(([count]) => count > 0).map(([count, key]) => label(key, count)).join(' ');
}

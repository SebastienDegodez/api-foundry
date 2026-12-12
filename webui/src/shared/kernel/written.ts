// How the portal writes a version and a date, the same on every page of the catalogue (FR-101, FR-301, NFR-03).

// The version as Microcks names it, written « v2.3.0 » when it starts with a digit.
export function versionText(version: string): string {
  return /^\d/.test(version) ? `v${version}` : version;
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

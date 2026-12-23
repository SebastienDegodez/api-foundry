import { describe, expect, it } from 'vitest';
import { dayAndTime, dayInUtc, groupedText, versionText } from './written';

describe('groupedText', () => {
  it.each([
    [0, '0'],
    [999, '999'],
    [1312, '1\u202F312'],
    [1240000, '1\u202F240\u202F000']
  ])('writes %i as %s', (count, text) => {
    expect(groupedText(count)).toBe(text);
  });
});

describe('versionText', () => {
  it.each([
    ['2.3.0', 'v2.3.0'],
    ['v1.3.0', 'v1.3.0'],
    ['latest', 'latest']
  ])('writes the version %s as « %s »', (version, text) => {
    expect(versionText(version)).toBe(text);
  });
});

describe('dayAndTime', () => {
  it('writes an instant in the person\'s time zone, its day then its time', () => {
    expect(dayAndTime(new Date(2026, 11, 9, 9, 50).toISOString())).toEqual(['2026-12-09', '09:50']);
  });

  it.each([null, undefined, '', 'not a date'])('writes nothing for %j', instant => {
    expect(dayAndTime(instant)).toBeNull();
  });
});

describe('dayInUtc', () => {
  it('writes the day of an instant in UTC, whatever its offset', () => {
    expect(dayInUtc('2027-01-06T00:30:00+02:00')).toBe('2027-01-05');
  });

  it.each([null, undefined, '', 'not a date'])('writes nothing for %j', instant => {
    expect(dayInUtc(instant)).toBeNull();
  });
});

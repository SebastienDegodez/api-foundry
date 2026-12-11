import { describe, expect, it } from 'vitest';
import { dayAndTime, versionText } from './written';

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

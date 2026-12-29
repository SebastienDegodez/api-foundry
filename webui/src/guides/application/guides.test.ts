import { describe, expect, it } from 'vitest';
import type { ApiGuides } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { changedText, isLaidOut, leftOutLines, openedAddress, originText, readGuides } from './guides';

const label: Label = (key, ...parameters) => [key, ...parameters].join(' ');
const guides = (changes: Partial<ApiGuides> = {}): ApiGuides => ({
  owner: { kind: 'team', teams: ['payments-team'] }, guides: [{ name: '01.md', title: 'Premier', changedAt: null }], leftOut: null, sharedWithPrivate: false, ...changes
});
const leftOut = { tooLong: ['a.md', 'b.md'], tooMany: 2, most: 50, longestKilobytes: 200 };

describe('guides', () => {
  it('is none for an API without guide, unless its team is told what was left out', async () => {
    const reading = (read: ApiGuides) => readGuides(fakeFoundryApi({ apiGuides: async () => read }), 'acme-payments');
    expect(await reading(guides())).toEqual(guides());
    expect(await reading(guides({ guides: [] }))).toBeNull();
    expect(await reading(guides({ guides: [], leftOut }))).not.toBeNull();
  });

  it('says who wrote the guides, and when one last changed if the forge told it', () => {
    expect(originText(label, guides())).toBe('ui.guides.origin payments-team');
    expect(changedText(label, { changedAt: '2026-12-20T12:00:00Z' })).toBe('ui.guides.changed 2026-12-20');
    expect(changedText(label, { changedAt: null })).toBeNull();
  });

  it('tells a line for each limit passed, and none otherwise', () => {
    expect(leftOutLines(label, guides())).toEqual([]);
    expect(leftOutLines(label, guides({ leftOut }))).toEqual(['ui.guides.leftOut.tooMany 2 50', 'ui.guides.leftOut.tooLong a.md, b.md 200']);
    expect(leftOutLines(label, guides({ leftOut: { ...leftOut, tooMany: 0 } }))).toEqual(['ui.guides.leftOut.tooLong a.md, b.md 200']);
    expect(leftOutLines(label, guides({ leftOut: { ...leftOut, tooLong: [] } }))).toEqual(['ui.guides.leftOut.tooMany 2 50']);
  });

  it('lays out a guide, unless its tables would hold more cells than a browser draws', () => {
    const table = (columns: number, rows: number) => `${'|a'.repeat(columns)}|\n${'|-'.repeat(columns)}|\n${'|1|\n'.repeat(rows)}`;
    expect([isLaidOut(''), isLaidOut('# Guide\n\n---\n'), isLaidOut(table(8, 2000)), isLaidOut(table(1000, 5000))]).toEqual([true, true, true, false]);
  });

  it('opens another site or a mail, and nothing else', () => {
    expect(['https://acme.example/a', 'HTTP://acme.example', 'mailto:api@acme.example'].map(openedAddress)).not.toContain(null);
    expect([undefined, '', '#suite', '02-suite.md', '/admin', '//acme.example', 'javascript:alert(1)', 'data:text/html,x', ' https://acme.example'].map(openedAddress).filter(Boolean)).toEqual([]);
  });
});

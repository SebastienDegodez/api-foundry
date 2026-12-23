import { describe, expect, it } from 'vitest';
import { shellWord } from './shell';

describe('shellWord', () => {
  it.each([
    ['refunds.create', 'refunds.create'],
    ['--from=2.3.0', '--from=2.3.0'],
    ['Order API', "'Order API'"],
    ['=ls', "'=ls'"],
    ['$(id)', "'$(id)'"],
    ["l'API", "'l'\\''API'"],
    ['', "''"]
  ])('writes %s as %s', (word, written) => {
    expect(shellWord(word)).toBe(written);
  });
});

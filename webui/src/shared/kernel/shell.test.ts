import { describe, expect, it } from 'vitest';
import { applyCommand, generateCommand, migrateCommand, shellWord } from './shell';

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

describe('the commands several pages give', () => {
  it('generates the client of an API, as the person types it', () => {
    expect(generateCommand('acme-payments', 'csharp')).toBe('foundry client generate acme-payments --lang csharp');
    expect(generateCommand('Order API', 'csharp')).toBe("foundry client generate 'Order API' --lang csharp");
  });

  it('migrates to a version of an API, a name or a version a shell would run between quotes', () => {
    expect(migrateCommand('acme-orders', '3.0.0')).toBe('foundry migrate acme-orders --to 3.0.0');
    expect(migrateCommand('Order API', '3;id')).toBe("foundry migrate 'Order API' --to '3;id'");
    expect(applyCommand('Order API', '3;id')).toBe("foundry migrate 'Order API' --to '3;id' --apply");
  });
});

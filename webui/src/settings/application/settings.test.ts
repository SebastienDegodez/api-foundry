import { describe, expect, it } from 'vitest';
import { MODES, changedSettings, databaseStatus, microcksStatus, outputs, refusedField } from './settings';

describe('the settings the person changed', () => {
  const read = { language: 'fr', retentionDays: '30' };

  it('leaves out each setting left as it was read', () => {
    expect(changedSettings(read, 'fr', '30')).toEqual({});
    expect(changedSettings(read, 'fr', ' 30 ')).toEqual({});
  });

  it('sends each changed setting as typed, trimmed', () => {
    expect(changedSettings(read, 'en', '30')).toEqual({ language: 'en' });
    expect(changedSettings(read, 'fr', 14)).toEqual({ retentionDays: '14' });
    expect(changedSettings(read, 'en', '45 ')).toEqual({ language: 'en', retentionDays: '45' });
  });

  it('never sends a language left blank when the one on disk is not a language of Foundry', () => {
    expect(changedSettings({ language: 'de', retentionDays: '7' }, '', '14')).toEqual({ retentionDays: '14' });
  });
});

describe('zone 3, the outputs of the space', () => {
  it('offers a pull request on each forge the space has a repository on, and always the ZIP', () => {
    expect(outputs([{ forge: 'github', name: 'payments/order-api' }])).toEqual({ github: true, azureDevOps: false,
      zip: true, target: 'payments/order-api' });
    expect(outputs([{ forge: 'azure-devops', name: 'contoso/Payments/orders' }, { forge: 'github', name: 'a/b' }]))
      .toEqual({ github: true, azureDevOps: true, zip: true, target: 'contoso/Payments/orders' });
  });

  it('offers only the ZIP to a space without repository', () => {
    expect(outputs([])).toEqual({ github: false, azureDevOps: false, zip: true, target: '' });
    expect(outputs(undefined)).toEqual({ github: false, azureDevOps: false, zip: true, target: '' });
  });
});

describe('zone 6, the status of Microcks', () => {
  it('says whether the Microcks of the instance answers', () => {
    expect(microcksStatus({ configured: true, reachable: true })).toBe('reachable');
    expect(microcksStatus({ configured: true, reachable: false })).toBe('unreachable');
    expect(microcksStatus({ configured: false, reachable: false })).toBe('none');
    expect(microcksStatus({ configured: true, reachable: null })).toBe('unknown');
  });

  it('is checking until Foundry answers, unknown when the question failed', () => {
    expect(microcksStatus(undefined)).toBe('checking');
    expect(microcksStatus(null)).toBe('unknown');
  });
});

describe('the database of the instance (#618 AC-04)', () => {
  it('says whether the database answers, and that the files need none', () => {
    expect(databaseStatus({ mode: 'postgresql', reachable: true })).toBe('reachable');
    expect(databaseStatus({ mode: 'postgresql', reachable: false })).toBe('unavailable');
    expect(databaseStatus({ mode: 'sqlite', reachable: null })).toBe('unknown');
    expect(databaseStatus({ mode: 'file', reachable: null })).toBe('none');
  });

  it('is checking until Foundry answers, unknown when the question failed', () => {
    expect(databaseStatus(undefined)).toBe('checking');
    expect(databaseStatus(null)).toBe('unknown');
  });
});

describe('where a refusal of Save is shown', () => {
  it('under the field that caused it', () => {
    expect(refusedField('PrLanguageNotSupported', { language: 'de', retentionDays: '14' })).toBe('language');
    expect(refusedField('RetentionDaysInvalid', { language: 'en', retentionDays: '45' })).toBe('retention');
    expect(refusedField('ConfigurationNotEditable', { retentionDays: '14' })).toBe('retention');
    expect(refusedField('ConfigurationNotEditable', { language: 'en' })).toBe('language');
  });
});

describe('the follow-up modes of zone 2', () => {
  it('names the modes a team chooses from', () => {
    expect(MODES).toEqual(['alert-pr-on-demand', 'alert-and-pr', 'pr-only']);
  });
});

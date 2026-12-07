// The forge's name is tested with forge.ts.
import { describe, expect, it } from 'vitest';
import { aiEngineRows, ignoredSwitch, skillKey, algorithmDescription, algorithmKey, algorithmState, algorithmVersion, chosenRepository, repositoryOption, thresholdText, valueCount, engineName,
  memoryKey, seenTimes, skillCommit, skillOrigin, skillRefusal, trafficValueKey, usesAi, flagMessages, editorFlags, ruleTitle, settingMark } from './context';
import { labelOf, type Label } from '../kernel/labels';

const labels = { 'ui.context.oneValue': '1 value', 'ui.context.valueCount': '{0} values',
  'ui.context.memory.times': '{0}×' };
const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);

describe('the Context screen', () => {
  it('shows how many times the team confirmed a learned value', () => {
    expect(seenTimes(label, 3)).toBe('3×');
  });

  it('keys a learned value by its field and its value', () => {
    expect(memoryKey({ field: 'customer.id', value: 'CUS-20931' })).toBe('customer.id\nCUS-20931');
    expect(memoryKey({ field: 'customer.id', value: 'CUS-20931' }))
      .not.toBe(memoryKey({ field: 'customer', value: 'id\nCUS-20931x' }));
  });

  it('counts the values of a dictionary', () => {
    expect(valueCount(label, 3)).toBe('3 values');
    expect(valueCount(label, 1)).toBe('1 value');
    expect(valueCount(label, 0)).toBe('0 values');
  });

  it('keeps the forge and the name of a target repository through its option', () => {
    const option = repositoryOption({ forge: 'azure-devops', name: 'contoso/Payments/order-api' });

    expect(option).toBe('azure-devops:contoso/Payments/order-api');
    expect(chosenRepository(option)).toEqual({ forge: 'azure-devops', name: 'contoso/Payments/order-api' });
  });

  it('shows the threshold with two decimals', () => {
    expect(thresholdText('0.9')).toBe('0.90');
    expect(thresholdText(0.8)).toBe('0.80');
    expect(thresholdText('high')).toBe('high');
  });

  it('lists each engine the instance enables then No AI, the space\'s choice marked', () => {
    const engines = [{ provider: 'copilot-cli', model: 'gpt-4.1' }];
    expect(aiEngineRows({ engines, chosen: 'copilot-cli' })).toEqual([
      { provider: 'copilot-cli', model: 'gpt-4.1', used: true }, { provider: null, model: null, used: false }]);
    expect(aiEngineRows({ engines, chosen: null }).map(row => row.used)).toEqual([false, true]);
    expect(aiEngineRows({ engines: [] })).toEqual([{ provider: null, model: null, used: true }]);
  });

  it('names an engine as its users do', () => {
    const label: Label = key => ({ 'ui.context.ai.none': 'No AI' } as Record<string, string>)[key] ?? key;
    expect(engineName(label, 'copilot-cli')).toBe('GitHub Copilot CLI');
    expect(engineName(label, 'other-engine')).toBe('other-engine');
    expect(engineName(label, null)).toBe('No AI');
  });

  it('names where a skill comes from as the mock-up does', () => {
    const named: Label = key => ({ 'ui.context.skills.company': 'Company', 'ui.context.skills.team': 'Team · .foundry/skills/' } as Record<string, string>)[key] ?? key;
    expect(skillOrigin(named, { from: 'company' })).toBe('Company');
    expect(skillOrigin(named, { from: 'team' })).toBe('Team · .foundry/skills/');
  });

  it('cites a skill by the first 7 characters of its commit, none without checkout', () => {
    expect(skillCommit({ commit: 'a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4' })).toBe('a41f9c2');
    expect(skillCommit({ commit: null })).toBeNull();
  });

  it('gives the reason of a refused skill in the person\'s language, an unknown code as it is', () => {
    const named: Label = key => ({ 'ui.context.skills.reason.SkillDescriptionMissing': 'no description' } as Record<string, string>)[key] ?? key;
    expect(skillRefusal(named, { reason: 'SkillDescriptionMissing' })).toBe('no description');
    expect(skillRefusal(named, { reason: 'SkillSomethingNew' })).toBe('SkillSomethingNew');
  });

  it('tells whether the space uses an AI, through which alone skills act', () => {
    expect(usesAi({ engines: [], chosen: 'copilot-cli' })).toBe(true);
    expect(usesAi({ engines: [], chosen: null })).toBe(false);
    expect(usesAi(null)).toBe(false);
  });

  it('lists the flags of a change as Foundry words them, none when it carries none', () => {
    const flagged = { flags: [{ reason: 'SecretSuspected', path: '.foundry/dictionaries/test-logins.yaml',
      detail: 'password', message: 'test-logins.yaml holds a value that looks like a credential (password).' }] };
    expect(flagMessages(flagged)).toEqual(['test-logins.yaml holds a value that looks like a credential (password).']);
    expect(flagMessages({ flags: [] })).toEqual([]);
    expect(flagMessages({})).toEqual([]);
    expect(flagMessages(null)).toEqual([]);
  });

  it('shows beside the editor only the flags of a preview made from the editor', () => {
    const flagged = { flags: [{ message: 'looks like a credential' }] };
    expect(editorFlags(flagged, 'dictionary')).toEqual(['looks like a credential']);
    expect(editorFlags(flagged, 'memory')).toEqual([]);
    expect(editorFlags(flagged, null)).toEqual([]);
  });
});

describe('values seen in traffic (E4.7)', () => {
  it('keys a value by its field, its value and its dictionary', () => {
    expect(trafficValueKey({ field: 'order.status', value: 'SHIPPED', dictionary: 'order-status.csv' }))
      .toBe('order.status\nSHIPPED\norder-status.csv');
  });
});

describe('the algorithms of zone 2', () => {
  const label: Label = key => ({ 'ui.context.algorithms.what.boundary.values': 'Min and max' } as Record<string, string>)[key] ?? key;

  it('describes an algorithm the message file knows and shows nothing for another', () => {
    expect(algorithmDescription(label, 'boundary.values')).toBe('Min and max');
    expect(algorithmDescription(label, 'contract.numbers')).toBe('');
  });

  it('tells the three states apart', () => {
    expect((['ON', 'OFF', 'ALWAYS_ON'] as const).map(state => algorithmState({ state }))).toEqual(['on', 'off', 'always']);
  });

  it('writes the version as the catalogue does and keys a row by identifier and version', () => {
    expect(algorithmVersion({ version: 1 })).toBe('v1');
    expect(algorithmKey({ algorithm: 'boundary.values', version: 1 })).toBe('boundary.values 1');
  });
});

describe('what the Context screen adds to the library', () => {
  it('writes a switch of disabledAlgorithms that changes nothing from its reason and its name', () => {
    const named: Label = (key, ...parameters) => labelOf({ 'ui.context.algorithms.ignored.UNKNOWN': '{0} is not an algorithm' }, key, ...parameters);
    expect(ignoredSwitch(named, { name: 'made.up', reason: 'UNKNOWN' })).toBe('made.up is not an algorithm');
  });

  it('keys a skill and a refused file by where they come from and their file', () => {
    expect(skillKey({ from: 'team', file: '.foundry/skills/refunds.md' })).toBe('team:.foundry/skills/refunds.md');
    expect(skillKey({ from: 'company', file: '.foundry/skills/refunds.md' }))
      .not.toBe(skillKey({ from: 'team', file: '.foundry/skills/refunds.md' }));
  });

  it('reads the flags of an absent field, or the empty list', () => {
    expect(editorFlags(undefined, 'dictionary')).toEqual([]);
  });
});

describe('the rules of zone 2', () => {
  it('marks each rule level and names the OWASP category of a security rule', () => {
    const titles = { 'ui.audit.title.audit.naming': 'Inconsistent naming', 'ui.audit.title.security.authentication': 'Authentication missing' };
    const titled: Label = (key, ...parameters) => labelOf(titles, key, ...parameters);
    expect(['error', 'warning', 'disabled', 'other'].map(settingMark)).toEqual(['✕', '!', '–', '']);
    expect(ruleTitle(titled, { rule: 'security.authentication', category: 'API2:2023' }))
      .toBe('Authentication missing · API2:2023');
    expect(ruleTitle(titled, { rule: 'audit.naming', category: '' })).toBe('Inconsistent naming');
  });
});

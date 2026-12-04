import { describe, expect, it } from 'vitest';
import { aiEngineRows, chosenRepository, diffKind, diffLine, forgeName, repositoryOption, thresholdText, valueCount, engineName,
  memoryKey, seenTimes, trafficValueKey } from './context.js';
import { labelOf } from './labels.js';

const labels = { 'ui.context.oneValue': '1 value', 'ui.context.valueCount': '{0} values',
  'ui.context.memory.times': '{0}×' };
const label = (key, ...parameters) => labelOf(labels, key, ...parameters);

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

  it('names the forge on the opening button', () => {
    expect(forgeName('github')).toBe('GitHub');
    expect(forgeName('azure-devops')).toBe('Azure DevOps');
    expect(forgeName('gitlab')).toBe('gitlab');
  });

  it('writes each diff line as a unified diff does', () => {
    expect(diffLine({ kind: 'ADDED', text: 'Paris-Brest' })).toBe('+ Paris-Brest');
    expect(diffLine({ kind: 'REMOVED', text: 'confidenceThreshold: 0.80' })).toBe('- confidenceThreshold: 0.80');
    expect(diffLine({ kind: 'UNCHANGED', text: 'name' })).toBe('  name');
    expect(diffKind({ kind: 'UNCHANGED', text: 'name' })).toBe('unchanged');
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
    const label = key => ({ 'ui.context.ai.none': 'No AI' }[key]);
    expect(engineName(label, 'copilot-cli')).toBe('GitHub Copilot CLI');
    expect(engineName(label, 'other-engine')).toBe('other-engine');
    expect(engineName(label, null)).toBe('No AI');
  });
});

describe('values seen in traffic (E4.7)', () => {
  it('keys a value by its field, its value and its dictionary', () => {
    expect(trafficValueKey({ field: 'order.status', value: 'SHIPPED', dictionary: 'order-status.csv' }))
      .toBe('order.status\nSHIPPED\norder-status.csv');
  });
});

import { describe, expect, it } from 'vitest';
import { chosenRepository, diffKind, diffLine, forgeName, repositoryOption, thresholdText, valueCount }
  from './context.js';
import { labelOf } from './labels.js';

const labels = { 'ui.context.oneValue': '1 value', 'ui.context.valueCount': '{0} values' };
const label = (key, ...parameters) => labelOf(labels, key, ...parameters);

describe('the Context screen', () => {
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
});

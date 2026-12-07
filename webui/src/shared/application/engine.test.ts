import { describe, expect, it } from 'vitest';
import { engineName } from './engine';
import type { Label } from '../kernel/labels';

describe('engineName', () => {
  it('names an engine as its users do', () => {
    const label: Label = key => ({ 'ui.context.ai.none': 'No AI' } as Record<string, string>)[key] ?? key;
    expect(engineName(label, 'copilot-cli')).toBe('GitHub Copilot CLI');
    expect(engineName(label, 'other-engine')).toBe('other-engine');
    expect(engineName(label, null)).toBe('No AI');
  });
});

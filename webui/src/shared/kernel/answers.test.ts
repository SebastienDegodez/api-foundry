import { describe, expect, it } from 'vitest';
import { answersView } from './answers';
import type { FieldType, OperationAnswer } from './foundry';

const label = (key: string, ...parameters: unknown[]) => [key.replace('ui.operations.', ''), ...parameters].join(' ');
const type = (kind: string, items: string | null = null): FieldType => ({ kind, items, format: null, unit: null });
const rules = { values: [], minimum: null, maximum: null, minLength: null, maxLength: null, pattern: null, minItems: null, maxItems: null };
const id = { name: 'id', place: 'response 200', type: type('string'), required: true, rules };
const answer = (status: string, more: Partial<OperationAnswer> = {}): OperationAnswer =>
  ({ status, readable: true, type: type('object'), fields: [id], description: null, ...more });
const contentOf = (more: Partial<OperationAnswer>) => answersView(label, { answers: [answer('200', { fields: [], ...more })] })?.lines[0]?.content;

describe('answersView', () => {
  it('writes each response with its description, its content and its fields', () => {
    expect(answersView(label, { answers: [answer('201', { description: 'Created' })] })).toEqual({
      note: null, lines: [{ status: '201', description: 'Created', content: 'type.object', opened: true, rows: [{ name: 'id', type: 'type.string', rule: 'required', meaning: { deprecated: null, description: null, values: [] } }] }]
    });
  });

  it('tells a list, a text, a response without content and one Foundry could not read apart', () => {
    expect(contentOf({ type: type('array', 'object') })).toBe('answers.list type.object');
    expect(contentOf({ type: type('array') })).toBe('answers.list type.unknown');
    expect(contentOf({ type: type('string') })).toBe('type.string');
    expect(contentOf({ type: null })).toBe('answers.empty');
    expect(contentOf({ type: null, readable: false })).toBe('answers.unread');
  });

  it('opens the first successful response that has fields, and no other', () => {
    const opened = (answers: OperationAnswer[]) => answersView(label, { answers })?.lines.filter(line => line.opened).map(line => line.status);
    expect(opened([answer('400'), answer('200', { fields: [] }), answer('201'), answer('202')])).toEqual(['201']);
    expect(opened([answer('400'), answer('default')])).toEqual([]);
  });

  it('says a contract that declares none, responses not read yet, and nothing when Foundry knows none', () => {
    expect(answersView(label, { answers: [] })).toEqual({ lines: [], note: 'answers.none' });
    expect(answersView(label, { answers: null, responses: ['201'] })).toEqual({ lines: [], note: 'answers.unknown' });
    expect(answersView(label, {})).toBeNull();
  });
});

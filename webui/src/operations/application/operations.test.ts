import { describe, expect, it } from 'vitest';
import type { FieldRules, FieldType, OperationExample, OperationField } from '../../shared/kernel/foundry';
import { cardLine, exampleLines, fieldRows, fieldTypeText, numberText, operationGroups, ruleText, verbAndPath, verifiedText } from './operations';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');
const french = (key: string, ...parameters: unknown[]) => {
  const patterns: Record<string, string> = {
    'ui.operations.type.string': 'chaîne',
    'ui.operations.type.integer': 'entier',
    'ui.operations.type.number': 'nombre',
    'ui.operations.type.boolean': 'booléen',
    'ui.operations.type.object': 'objet',
    'ui.operations.type.array.string': 'tableau de chaînes',
    'ui.operations.type.unit': '{0} en {1}',
    'ui.operations.type.format': '{0}, {1}',
    'ui.operations.number.group': ' ',
    'ui.operations.number.decimal': ',',
    'ui.operations.required': 'requis',
    'ui.operations.optional': 'facultatif',
    'ui.operations.rule.between': 'de {0} à {1}',
    'ui.operations.rule.values': 'parmi {0}',
    'ui.operations.rule.length.atMost': '{0} caractères au plus',
    'ui.operations.separator': ' · ',
    'ui.operations.verified': 'vérifié le {0}',
    'ui.operations.stale': '{0} · ancienne'
  };
  return (patterns[key] ?? key).replace(/\{(\d+)\}/g, (_match, index: string) => String(parameters[Number(index)] ?? ''));
};
const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();
const noRules: FieldRules = { values: [], minimum: null, maximum: null, minLength: null, maxLength: null, pattern: null, minItems: null, maxItems: null };
const type = (overrides: Partial<FieldType>): FieldType => ({ kind: null, items: null, format: null, unit: null, ...overrides });
const field = (overrides: Partial<OperationField>): OperationField =>
  ({ name: 'amount', place: 'body', type: type({ kind: 'integer' }), required: false, rules: noRules, ...overrides });

describe('operations', () => {
  it.each([
    [type({ kind: 'string' }), 'chaîne'],
    [type({ kind: 'integer' }), 'entier'],
    [type({ kind: 'number' }), 'nombre'],
    [type({ kind: 'boolean' }), 'booléen'],
    [type({ kind: 'object' }), 'objet'],
    [type({ kind: 'array', items: 'string' }), 'tableau de chaînes'],
    [type({ kind: 'string', format: 'date' }), 'chaîne, date'],
    [type({ kind: 'integer', unit: 'centimes' }), 'entier en centimes']
  ])('writes the type %j in French as « %s », never as the contract writes it', (declared, text) => {
    expect(fieldTypeText(french, declared)).toBe(text);
  });

  it.each([
    [type({ kind: 'array', items: 'integer' }), 'ui.operations.type.array.integer'],
    [type({ kind: 'array' }), 'ui.operations.type.array'],
    [type({ kind: 'array', items: 'string', format: 'date' }), 'ui.operations.type.format|ui.operations.type.array.string|date'],
    [type({ kind: 'integer', format: 'int64', unit: 'centimes' }), 'ui.operations.type.format|ui.operations.type.unit|ui.operations.type.integer|centimes|int64'],
    [type({}), 'ui.operations.type.unknown'],
    [type({ kind: 'file' }), 'ui.operations.type.unknown']
  ])('writes the type %j from its label keys: items, unit, then format', (declared, text) => {
    expect(fieldTypeText(label, declared)).toBe(text);
  });

  it.each([
    ['99999999', '99 999 999'],
    ['1', '1'],
    ['1000', '1 000'],
    ['0.01', '0,01'],
    ['-12500.5', '-12 500,5'],
    ['1e3', '1e3']
  ])('writes the number %s as the person reads it, « %s » in French', (written, text) => {
    expect(numberText(french, written)).toBe(text);
  });

  it('writes the rules of amount, currency and reason as the contract gives them, required or optional first', () => {
    expect(ruleText(french, field({ required: true, rules: { ...noRules, minimum: { value: '1', exclusive: false }, maximum: { value: '99999999', exclusive: false } } })))
      .toBe('requis · de 1 à 99 999 999');
    expect(ruleText(french, field({ required: true, rules: { ...noRules, values: ['EUR', 'USD', 'GBP'] } }))).toBe('requis · parmi EUR, USD, GBP');
    expect(ruleText(french, field({ rules: { ...noRules, maxLength: 140 } }))).toBe('facultatif · 140 caractères au plus');
    expect(ruleText(french, field({}))).toBe('facultatif');
  });

  it.each([
    [{ minimum: { value: '1', exclusive: false } }, 'ui.operations.rule.atLeast|1'],
    [{ maximum: { value: '9', exclusive: false } }, 'ui.operations.rule.atMost|9'],
    [{ minimum: { value: '0', exclusive: true } }, 'ui.operations.rule.above|0'],
    [{ maximum: { value: '9', exclusive: true } }, 'ui.operations.rule.below|9'],
    [{ minimum: { value: '0', exclusive: true }, maximum: { value: '9', exclusive: false } }, 'ui.operations.rule.above|0 · ui.operations.rule.atMost|9'],
    [{ minLength: 2, maxLength: 5 }, 'ui.operations.rule.length.between|2|5'],
    [{ minLength: 2 }, 'ui.operations.rule.length.atLeast|2'],
    [{ maxLength: 5 }, 'ui.operations.rule.length.atMost|5'],
    [{ pattern: '^[A-Z]{3}$' }, 'ui.operations.rule.pattern|^[A-Z]{3}$'],
    [{ minItems: 1, maxItems: 3 }, 'ui.operations.rule.items.between|1|3'],
    [{ minItems: 1 }, 'ui.operations.rule.items.atLeast|1'],
    [{ maxItems: 3 }, 'ui.operations.rule.items.atMost|3']
  ])('writes the rule %j', (rules, text) => {
    const written = (key: string, ...parameters: unknown[]) => key === 'ui.operations.separator' ? ' · ' : label(key, ...parameters);
    expect(ruleText(written, field({ rules: { ...noRules, ...rules } }))).toBe(`ui.operations.optional · ${text}`);
  });

  it('names a parameter by where it is sent, a field of the body by its name alone', () => {
    expect(fieldRows(label, [field({ name: 'paymentId', place: 'path', required: true, type: type({ kind: 'string' }) }), field({ name: 'reason', type: type({ kind: 'string' }) })]))
      .toEqual([
        { key: 'path paymentId', name: 'paymentId', place: 'ui.operations.place.path', type: 'ui.operations.type.string', rule: 'ui.operations.required' },
        { key: 'body reason', name: 'reason', place: null, type: 'ui.operations.type.string', rule: 'ui.operations.optional' }
      ]);
  });

  it('groups the operations by their group, in the order Foundry listed them, those of no group last', () => {
    expect(operationGroups(label, [
      { operation: 'payments.capture', key: 'POST /payments/{paymentId}/capture', group: 'paiements' },
      { operation: 'GET /health', key: 'GET /health', group: null },
      { operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements' },
      { operation: 'payments.list', key: 'GET /payments', group: 'paiements' }
    ])).toEqual([
      { name: 'paiements', operations: [
        { operation: 'payments.capture', key: 'POST /payments/{paymentId}/capture', group: 'paiements', verb: 'POST', path: '/payments/{paymentId}/capture' },
        { operation: 'payments.list', key: 'GET /payments', group: 'paiements', verb: 'GET', path: '/payments' }] },
      { name: 'remboursements', operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements', verb: 'POST', path: '/refunds' }] },
      { name: 'ui.operations.noGroup', operations: [{ operation: 'GET /health', key: 'GET /health', group: null, verb: 'GET', path: '/health' }] }
    ]);
  });

  it.each([
    [{ owner: { kind: 'team' as const, teams: ['payments-team'] }, version: '2.3.0' }, 'payments-team · version 2.3.0'],
    [{ owner: { kind: 'unknown' as const, teams: [] }, version: '1.0.0' }, 'propriétaire inconnu · version 1.0.0'],
    [{ owner: { kind: 'common' as const, teams: [] }, version: '1.3.0' }, 'API commune · version 1.3.0']
  ])('writes the card of the API %j as « %s »', (api, text) => {
    const written = (key: string, ...parameters: unknown[]) => ({
      'ui.operations.card.line': `${parameters[0]} · version ${parameters[1]}`,
      'ui.catalogue.owner.unknown': 'propriétaire inconnu',
      'ui.catalogue.owner.common': 'API commune'
    } as Record<string, string>)[key] ?? key;
    expect(cardLine(written, api)).toBe(text);
  });

  it.each([
    [{ verifiedAt: local(2026, 12, 9, 10, 40), stale: false }, 'vérifié le 2026-12-09 10:40'],
    [{ verifiedAt: local(2026, 12, 7, 8, 0), stale: true }, 'vérifié le 2026-12-07 08:00 · ancienne'],
    [{ verifiedAt: null, stale: false }, null]
  ])('dates the page by its last verification %j, « ancienne » once Foundry finds it stale', (page, text) => {
    expect(verifiedText(french, page)).toBe(text);
  });

  // EP-001-S07 (FR-104, NFR-02): each example as the page writes it, from the facts Foundry gives; never a value, never
  // « vérifié » (AC-04).
  const examples = (key: string, ...parameters: unknown[]) => {
    const patterns: Record<string, string> = {
      'ui.operations.examples.nominal': 'nominal',
      'ui.operations.examples.error': 'erreur {0}',
      'ui.operations.examples.errorUnknown': 'erreur',
      'ui.operations.examples.technique': 'technique : {0}',
      'ui.operations.examples.provenance': 'provenance : {0}',
      'ui.operations.examples.noProvenance': 'provenance : —',
      'ui.operations.examples.reviewed': 'relu et livré',
      'ui.operations.examples.reviewedBy': 'relu par {0} le {1}',
      'ui.operations.examples.reviewedByUndated': 'relu par {0}',
      'ui.operations.examples.automatic': 'accepté par la règle automatique, non relu',
      'ui.operations.examples.delivered': 'livré le {0}',
      'ui.origin.kind.dictionary': 'dictionnaire',
      'ui.origin.kind.technique': 'technique'
    };
    return (patterns[key] ?? key).replace(/\{(\d+)\}/g, (_placeholder, index: string) => String(parameters[Number(index)]));
  };
  const technique = (code: string) => ({ nominal: 'Nominal', 'declared-error': 'Erreurs déclarées' })[code] ?? code;
  const example = (overrides: Partial<OperationExample>): OperationExample => ({
    example: 'remboursement-total', kind: 'nominal', status: '201', technique: 'nominal', origins: ['dictionary'],
    reviewedBy: 'Inès Garnier', reviewedAt: '2026-12-08T09:12:00Z', deliveredAt: '2026-12-08T16:30:00Z', ...overrides
  });

  it('writes each example reviewed and delivered with its kind, technique, provenance and reviewer, then apart those of the automatic rule', () => {
    const local = (day: number, hours: number) => new Date(2026, 11, day, hours, 0).toISOString();
    expect(exampleLines(examples, technique, {
      reviewed: [
        example({ reviewedAt: local(8, 9) }),
        example({ example: 'montant-superieur-au-paiement', kind: 'error', status: '422', technique: 'declared-error', origins: ['technique'], reviewedAt: local(8, 9) }),
        example({ example: 'remboursement-sans-statut', kind: 'error', status: null, technique: 'constraint-negative', origins: [], reviewedAt: null })],
      automatic: [example({ example: 'remboursement-partiel', reviewedBy: null, reviewedAt: null, deliveredAt: local(10, 9) })]
    })).toEqual({
      reviewed: [
        { key: 'remboursement-total', name: 'remboursement-total', kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire',
          standing: 'relu et livré', by: 'relu par Inès Garnier le 2026-12-08' },
        { key: 'montant-superieur-au-paiement', name: 'montant-superieur-au-paiement', kind: 'erreur 422', technique: 'technique : Erreurs déclarées',
          provenance: 'provenance : technique', standing: 'relu et livré', by: 'relu par Inès Garnier le 2026-12-08' },
        { key: 'remboursement-sans-statut', name: 'remboursement-sans-statut', kind: 'erreur', technique: 'technique : constraint-negative',
          provenance: 'provenance : —', standing: 'relu et livré', by: 'relu par Inès Garnier' }],
      automatic: [
        { key: 'remboursement-partiel', name: 'remboursement-partiel', kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire',
          standing: 'accepté par la règle automatique, non relu', by: 'livré le 2026-12-10' }]
    });
  });

  it.each([null, undefined])('writes no example before Foundry answered them (%s)', answered => {
    expect(exampleLines(examples, technique, answered)).toEqual({ reviewed: [], automatic: [] });
  });

  it('never writes « vérifié » for an example', () => {
    const lines = exampleLines(examples, technique, { reviewed: [example({})], automatic: [example({ reviewedBy: null, reviewedAt: null })] });
    expect(JSON.stringify(lines)).not.toMatch(/vérifié/);
  });

  // The menu and the title of the mock-up show the verb in a chip, then the path: « POST » and « /refunds ».
  it.each([
    ['POST /refunds', { verb: 'POST', path: '/refunds' }],
    ['DELETE /methods/{id}', { verb: 'DELETE', path: '/methods/{id}' }],
    ['refunds.create', { verb: null, path: 'refunds.create' }],
    ['post /refunds', { verb: null, path: 'post /refunds' }],
    ['POST ', { verb: null, path: 'POST ' }]
  ])('splits the key %s into its verb and its path', (key, parts) => {
    expect(verbAndPath(key)).toEqual(parts);
  });
});

import { describe, expect, it } from 'vitest';
import type { FieldRules, FieldType, OperationExample, OperationField, OperationTraffic } from '../../shared/kernel/foundry';
import { apiTrafficText, cardFacts, cardLine, consumerLines, exampleLines, examplesByOperation, fieldRows, operationDivergencesText, operationGroups, operationTrafficText, qualityFacts, verbAndPath, verifiedText } from './operations';
import { fieldTypeText, numberText, ruleText } from '../../shared/kernel/fields';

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
    'ui.operations.stale': '{0} · ancienne',
    'ui.operations.traffic.calls.one': '{0} sur {1} appel',
    'ui.operations.traffic.calls.many': '{0} sur {1} appels',
    'ui.operations.traffic.notCounted': 'non compté',
    'ui.operations.traffic.observed.one': '{0} appel observé',
    'ui.operations.traffic.observed.many': '{0} appels observés',
    'ui.operations.traffic.notObserved': 'opération non observée',
    'ui.operations.traffic.card.zero': '{0} opération observée sur {1}',
    'ui.operations.traffic.card.one': '{0} opération observée sur {1}',
    'ui.operations.traffic.card.many': '{0} opérations observées sur {1}',
    'ui.operations.traffic.dated': '{0} · comptes du {1} · vu il y a {2}',
    'ui.operations.consumers.calls.one': '{0} · {1} appel',
    'ui.operations.consumers.calls.many': '{0} · {1} appels',
    'ui.operations.consumers.unidentified': 'appelant non identifié',
    'ui.operations.consumers.none': 'aucun consommateur vu dans le trafic',
    'ui.operations.consumers.seen': 'vu le {0} à {1}',
    'ui.catalogue.age.days': '{0} j',
    'ui.catalogue.age.hours': '{0} h',
    'ui.catalogue.age.minutes': '{0} min'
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
        { key: 'path paymentId', name: 'paymentId', place: 'ui.operations.place.path', type: 'ui.operations.type.string', rule: 'ui.operations.required', seen: null, added: null, meaning: { deprecated: null, description: null, values: [] } },
        { key: 'body reason', name: 'reason', place: null, type: 'ui.operations.type.string', rule: 'ui.operations.optional', seen: null, added: null, meaning: { deprecated: null, description: null, values: [] } }
      ]);
  });

  // EP-001-S11: the column « Vu dans le trafic », as Foundry counted the calls of the last seven days.
  const refundsCreate = (overrides: Partial<OperationTraffic>): OperationTraffic => ({
    observed: true, calls: 1284, countedAt: local(2026, 12, 9, 8, 30), ageMinutes: 120, stale: false,
    fields: [{ name: 'paymentId', calls: 1284 }, { name: 'amount', calls: 1284 }, { name: 'currency', calls: 0 }, { name: 'reason', calls: 1102 }, { name: 'metadata', calls: 37 }],
    consumers: [{ service: 'checkout-service', calls: 1284 }], unidentified: 0,
    ...overrides
  });

  it('writes for each field of refunds.create the calls it appears in out of those of the operation, 0 for one never seen, never an alert', () => {
    const fields = ['paymentId', 'amount', 'currency', 'reason', 'metadata'].map(name => field({ name }));

    expect(fieldRows(french, fields, refundsCreate({})).map(row => [row.name, row.seen])).toEqual([
      ['paymentId', '1 284 sur 1 284 appels'],
      ['amount', '1 284 sur 1 284 appels'],
      ['currency', '0 sur 1 284 appels'],
      ['reason', '1 102 sur 1 284 appels'],
      ['metadata', '37 sur 1 284 appels']
    ]);
  });

  it('writes « non compté » for a parameter or a field of the items of an array, which the counts do not cover', () => {
    const traffic = refundsCreate({ fields: [{ name: 'paymentId', calls: 1284 }] });

    expect(fieldRows(french, [field({ name: 'paymentId', place: 'path' }), field({ name: 'lines[].sku' })], traffic).map(row => row.seen))
      .toEqual(['non compté', 'non compté']);
  });

  it.each([null, undefined])('writes no count of a field before Foundry counted the traffic of the operation (%s)', traffic => {
    expect(fieldRows(french, [field({ name: 'reason' })], traffic)[0]?.seen).toBeNull();
  });

  it('writes no count of a field of an operation nobody called', () => {
    expect(fieldRows(french, [field({ name: 'reason' })], refundsCreate({ observed: false, calls: 0, fields: [] }))[0]?.seen).toBeNull();
  });

  it('dates the traffic of refunds.create, « vu il y a 2 h », and of refunds.cancel nobody called, « opération non observée »', () => {
    expect(operationTrafficText(french, refundsCreate({}))).toBe('1 284 appels observés · comptes du 2026-12-09 08:30 · vu il y a 2 h');
    expect(operationTrafficText(french, refundsCreate({ observed: false, calls: 0, fields: [] })))
      .toBe('opération non observée · comptes du 2026-12-09 08:30 · vu il y a 2 h');
  });

  it('marks « ancienne » counts Foundry finds beyond the threshold, those of 2026-12-01 09:10 eight days later', () => {
    expect(operationTrafficText(french, refundsCreate({ countedAt: local(2026, 12, 1, 9, 10), ageMinutes: 8 * 24 * 60 + 80, stale: true })))
      .toBe('1 284 appels observés · comptes du 2026-12-01 09:10 · vu il y a 8 j 1 h · ancienne');
  });

  it('writes on the card of acme-payments « 12 opérations observées sur 14 », dated', () => {
    expect(apiTrafficText(french, { observed: 12, operations: 14, countedAt: local(2026, 12, 9, 8, 30), ageMinutes: 120, stale: false }))
      .toBe('12 opérations observées sur 14 · comptes du 2026-12-09 08:30 · vu il y a 2 h');
  });

  it('lists the services seen calling refunds.create in Foundry\'s order, each with its calls, dated « vu le … à … »', () => {
    expect(consumerLines(french, refundsCreate({
      calls: 1596, countedAt: local(2026, 12, 9, 10, 20),
      consumers: [{ service: 'checkout-service', calls: 1284 }, { service: 'orders-service', calls: 312 }]
    }))).toEqual({
      lines: ['checkout-service · 1 284 appels', 'orders-service · 312 appels'],
      seen: 'vu le 2026-12-09 à 10:20',
      stale: false
    });
  });

  it('writes the calls of no named caller apart, « appelant non identifié · 40 appels », after the services named', () => {
    expect(consumerLines(french, refundsCreate({ calls: 97, consumers: [{ service: 'loyalty-batch', calls: 57 }], unidentified: 40 }))?.lines)
      .toEqual(['loyalty-batch · 57 appels', 'appelant non identifié · 40 appels']);
    expect(consumerLines(french, refundsCreate({ calls: 1, consumers: [], unidentified: 1 }))?.lines).toEqual(['appelant non identifié · 1 appel']);
  });

  it('says « aucun consommateur vu dans le trafic », dated, for an operation nobody called, and « ancienne » beyond the threshold', () => {
    expect(consumerLines(french, refundsCreate({ observed: false, calls: 0, fields: [], consumers: [], unidentified: 0, countedAt: local(2026, 12, 9, 10, 20) })))
      .toEqual({ lines: ['aucun consommateur vu dans le trafic'], seen: 'vu le 2026-12-09 à 10:20', stale: false });
    expect(consumerLines(french, refundsCreate({ countedAt: local(2026, 12, 1, 9, 10), stale: true }))?.seen).toBe('vu le 2026-12-01 à 09:10 · ancienne');
  });

  it('shows no consumer before Foundry counted the traffic of the operation', () => {
    expect(consumerLines(french, null)).toBeNull();
    expect(consumerLines(french, undefined)).toBeNull();
  });

  it('writes a single call and a single operation observed in the singular', () => {
    const once = refundsCreate({ calls: 1, fields: [{ name: 'reason', calls: 1 }] });

    expect(fieldRows(french, [field({ name: 'reason' })], once)[0]?.seen).toBe('1 sur 1 appel');
    expect(operationTrafficText(french, once)).toBe('1 appel observé · comptes du 2026-12-09 08:30 · vu il y a 2 h');
    expect([0, 1, 2].map(observed => apiTrafficText(french, { observed, operations: 14, countedAt: local(2026, 12, 9, 8, 30), ageMinutes: 120, stale: false })))
      .toEqual([
        '0 opération observée sur 14 · comptes du 2026-12-09 08:30 · vu il y a 2 h',
        '1 opération observée sur 14 · comptes du 2026-12-09 08:30 · vu il y a 2 h',
        '2 opérations observées sur 14 · comptes du 2026-12-09 08:30 · vu il y a 2 h'
      ]);
  });

  it.each([null, undefined])('writes no traffic before Foundry counted it (%s)', traffic => {
    expect([operationTrafficText(french, traffic), apiTrafficText(french, traffic)]).toEqual([null, null]);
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
    [{ owner: { kind: 'common' as const, teams: [] }, version: '1.3.0' }, 'Sans propriétaire · version 1.3.0']
  ])('writes the card of the API %j as « %s »', (api, text) => {
    const written = (key: string, ...parameters: unknown[]) => ({
      'ui.operations.card.line': `${parameters[0]} · version ${parameters[1]}`,
      'ui.catalogue.owner.unknown': 'propriétaire inconnu',
      'ui.catalogue.owner.common': 'Sans propriétaire'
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
  // « vérifié » unless Foundry says it is verified (EP-001-S13).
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
      'ui.operations.examples': 'Exemples relus et livrés',
      'ui.operations.examples.verified': 'vérifié',
      'ui.operations.examples.replayedOn': 'Rejoué dans Microcks le {0}',
      'ui.operations.examples.replayedBadge': '✓ Rejoué dans Microcks',
      'ui.operations.examples.reviewedLastFailed': 'relu et livré · dernier test échoué le {0}',
      'ui.operations.examples.automaticReplayed': 'accepté par la règle automatique, non relu · rejoué dans Microcks',
      'ui.operations.examples.verifiedTitle': 'Exemples vérifiés',
      'ui.operations.examples.allReplayed.many': '{0} exemples · chacun rejoué dans Microcks',
      'ui.operations.examples.allReplayed.one': '{0} exemple · rejoué dans Microcks',
      'ui.operations.examples.someVerified': '{0} sur {1} vérifiés dans Microcks',
      'ui.operations.examples.tab': '{0} · {1}',
      'ui.origin.kind.dictionary': 'dictionnaire',
      'ui.origin.kind.technique': 'technique'
    };
    return (patterns[key] ?? key).replace(/\{(\d+)\}/g, (_placeholder, index: string) => String(parameters[Number(index)]));
  };
  const technique = (code: string) => ({ nominal: 'Nominal', 'declared-error': 'Erreurs déclarées' })[code] ?? code;
  const example = (overrides: Partial<OperationExample>): OperationExample => ({
    example: 'remboursement-total', kind: 'nominal', status: '201', technique: 'nominal', origins: ['dictionary'],
    reviewedBy: 'Inès Garnier', reviewedAt: '2026-12-08T09:12:00Z', deliveredAt: '2026-12-08T16:30:00Z', verified: false, lastTest: null, ...overrides
  });
  const plain = { badge: null, replayed: null, verified: false };

  it('writes each example reviewed and delivered with its kind, technique, provenance and reviewer, then apart those of the automatic rule', () => {
    const local = (day: number, hours: number) => new Date(2026, 11, day, hours, 0).toISOString();
    expect(exampleLines(examples, technique, {
      reviewed: [
        example({ reviewedAt: local(8, 9) }),
        example({ example: 'montant-superieur-au-paiement', kind: 'error', status: '422', technique: 'declared-error', origins: ['technique'], reviewedAt: local(8, 9) }),
        example({ example: 'remboursement-sans-statut', kind: 'error', status: null, technique: 'constraint-negative', origins: [], reviewedAt: null })],
      automatic: [example({ example: 'remboursement-partiel', reviewedBy: null, reviewedAt: null, deliveredAt: local(10, 9) })],
      allVerified: false
    })).toEqual({
      title: 'Exemples relus et livrés',
      subtitle: null,
      reviewed: [
        { key: 'remboursement-total', name: 'remboursement-total', kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire',
          standing: 'relu et livré', by: 'relu par Inès Garnier le 2026-12-08', tab: 'remboursement-total', exchange: null, ...plain },
        { key: 'montant-superieur-au-paiement', name: 'montant-superieur-au-paiement', kind: 'erreur 422', technique: 'technique : Erreurs déclarées',
          provenance: 'provenance : technique', standing: 'relu et livré', by: 'relu par Inès Garnier le 2026-12-08', tab: 'montant-superieur-au-paiement · 422',
          exchange: null, ...plain },
        { key: 'remboursement-sans-statut', name: 'remboursement-sans-statut', kind: 'erreur', technique: 'technique : constraint-negative',
          provenance: 'provenance : —', standing: 'relu et livré', by: 'relu par Inès Garnier', tab: 'remboursement-sans-statut', exchange: null, ...plain }],
      automatic: [
        { key: 'remboursement-partiel', name: 'remboursement-partiel', kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire',
          standing: 'accepté par la règle automatique, non relu', by: 'livré le 2026-12-10', tab: 'remboursement-partiel', exchange: null, ...plain }]
    });
  });

  // EP-001-S22 (AC-01, AC-03): each example with its request and its response as Microcks imported them, never reformatted.
  it('writes the request and the response of an example as written, titled by the status of the response', () => {
    const labelled = (key: string, ...parameters: unknown[]) => ({
      'ui.operations.examples.request': 'Requête',
      'ui.operations.examples.response': `Réponse · ${String(parameters[0])}`,
      'ui.operations.examples.responseUnknown': 'Réponse',
      'ui.operations.examples.emptyBody': '(vide)',
      'ui.operations.examples.tab': `${String(parameters[0])} · ${String(parameters[1])}`
    })[key] ?? examples(key, ...parameters);
    const [partial, tooHigh, unknown] = exampleLines(labelled, technique, {
      reviewed: [
        example({ example: 'remboursement-partiel', exchange: { request: '{ "amount": 25.00 }', status: '201', response: '{"refundId":"rf_7HK2Qa"}' } }),
        example({ example: 'montant-trop-eleve', kind: 'error', status: '422', exchange: { request: '', status: '422', response: null } }),
        example({ example: 'sans-reponse', exchange: { request: '{}', status: null, response: null } })],
      automatic: [], allVerified: false
    }).reviewed;
    expect([partial?.tab, partial?.exchange]).toEqual(['remboursement-partiel',
      { requestTitle: 'Requête', request: '{ "amount": 25.00 }', responseTitle: 'Réponse · 201', response: '{"refundId":"rf_7HK2Qa"}' }]);
    expect([tooHigh?.tab, tooHigh?.exchange]).toEqual(['montant-trop-eleve · 422',
      { requestTitle: 'Requête', request: '(vide)', responseTitle: 'Réponse · 422', response: '(vide)' }]);
    expect(unknown?.exchange?.responseTitle).toBe('Réponse');
  });

  // EP-001-S22 (AC-02): values seen in the recette traffic say so, never showing one.
  it('writes « Valeurs vues dans le trafic de recette » for an example whose values come from the traffic', () => {
    const labelled = (key: string, ...parameters: unknown[]) =>
      key === 'ui.operations.examples.trafficValues' ? 'Valeurs vues dans le trafic de recette' : examples(key, ...parameters);
    const [traffic, mixed] = exampleLines(labelled, technique, {
      reviewed: [example({ origins: ['traffic'] }), example({ example: 'mixte', origins: ['traffic', 'dictionary'] })], automatic: [], allVerified: false
    }).reviewed;
    expect([traffic?.provenance, mixed?.provenance]).toEqual(['Valeurs vues dans le trafic de recette', 'provenance : ui.origin.kind.traffic, dictionnaire']);
  });

  it.each([null, undefined])('writes no example before Foundry answered them (%s)', answered => {
    expect(exampleLines(examples, technique, answered)).toEqual({ title: 'Exemples relus et livrés', subtitle: null, reviewed: [], automatic: [] });
  });

  it('never writes « vérifié » for an example no test replayed', () => {
    const lines = exampleLines(examples, technique, { reviewed: [example({})], automatic: [example({ reviewedBy: null, reviewedAt: null })], allVerified: false });
    expect(JSON.stringify(lines)).not.toMatch(/vérifié|Rejoué/);
  });

  // EP-001-S13 (FR-104): each example from what Foundry says of its last test in Microcks, never deciding « vérifié » itself.
  const day = (date: number, hours: number) => new Date(2026, 11, date, hours, 10).toISOString();
  const passed = (date: number) => ({ outcome: 'passed' as const, at: day(date, 6) });
  const failed = (date: number) => ({ outcome: 'failed' as const, at: day(date, 6) });

  it('writes a verified example « vérifié », replayed in Microcks on the day of its last test, with the badge (AC-01)', () => {
    const [line] = exampleLines(examples, technique, { reviewed: [example({ example: 'refund-25-eur', verified: true, lastTest: passed(8) })], automatic: [], allVerified: true }).reviewed;
    expect(line).toMatchObject({ standing: 'vérifié', replayed: 'Rejoué dans Microcks le 2026-12-08', badge: '✓ Rejoué dans Microcks', verified: true,
      technique: 'technique : Nominal', provenance: 'provenance : dictionnaire', by: 'relu par Inès Garnier le 2026-12-08' });
  });

  it.each([
    ['never replayed (AC-03)', null, 'relu et livré'],
    ['whose last test failed (AC-04)', failed(8), 'relu et livré · dernier test échoué le 2026-12-08']
  ])('writes a reviewed example %s « %s », without « Rejoué dans Microcks » nor « vérifié »', (_case, lastTest, standing) => {
    const [line] = exampleLines(examples, technique, { reviewed: [example({ lastTest })], automatic: [], allVerified: false }).reviewed;
    expect(line).toMatchObject({ standing, replayed: null, badge: null, verified: false });
  });

  it.each([
    [passed(8), 'accepté par la règle automatique, non relu · rejoué dans Microcks'],
    [failed(8), 'accepté par la règle automatique, non relu'],
    [null, 'accepté par la règle automatique, non relu']
  ])('writes an example of the automatic rule whose last test is %j « %s », never verified (AC-05)', (lastTest, standing) => {
    const [line] = exampleLines(examples, technique, { reviewed: [], automatic: [example({ reviewedBy: null, reviewedAt: null, lastTest })], allVerified: false }).automatic;
    expect(line).toMatchObject({ standing, replayed: null, badge: null, verified: false });
  });

  it.each([
    ['every reviewed example verified (AC-maquette-2)', [true, true], true, 'Exemples vérifiés', '2 exemples · chacun rejoué dans Microcks'],
    ['its one reviewed example verified', [true], true, 'Exemples vérifiés', '1 exemple · rejoué dans Microcks'],
    ['some reviewed examples verified', [true, false, false], false, 'Exemples relus et livrés', '1 sur 3 vérifiés dans Microcks'],
    ['no reviewed example verified', [false, false], false, 'Exemples relus et livrés', null]
  ])('titles the examples of an operation with %s « %s »', (_case, verified, allVerified, title, subtitle) => {
    const reviewed = verified.map((isVerified, rank) => example({ example: `exemple-${rank}`, verified: isVerified, lastTest: isVerified ? passed(8) : null }));
    expect(exampleLines(examples, technique, { reviewed, automatic: [example({ reviewedBy: null, reviewedAt: null, lastTest: passed(8) })], allVerified }))
      .toMatchObject({ title, subtitle });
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

  // EP-001-S24 (Q4): an operation of an Events API is named by its direction then its channel, as Microcks serves it; its
  // chip reads « PUB » or « SUB », and the menu lists those of no group under « Événements », after the others.
  it.each([
    ['SUBSCRIBE orders/created', { verb: 'SUB', path: 'orders/created', event: true }],
    ['PUBLISH orders/cancel', { verb: 'PUB', path: 'orders/cancel', event: true }],
    ['SEND orderCreated', { verb: 'SUB', path: 'orderCreated', event: true }],
    ['RECEIVE cancelOrder', { verb: 'PUB', path: 'cancelOrder', event: true }]
  ])('reads %s as an operation Événements', (key, expected) => {
    expect(verbAndPath(key)).toEqual(expected);
  });

  it('lists the operations Événements under « Événements », after those of no group', () => {
    expect(operationGroups(label, [
      { operation: 'SUBSCRIBE orders/created', key: 'SUBSCRIBE orders/created', group: null },
      { operation: 'GET /health', key: 'GET /health', group: null },
      { operation: 'PUBLISH orders/cancel', key: 'PUBLISH orders/cancel', group: null }
    ]).map(group => [group.name, group.operations.map(operation => `${operation.verb} ${operation.path}`)])).toEqual([
      ['ui.operations.noGroup', ['GET /health']],
      ['ui.operations.events', ['SUB orders/created', 'PUB orders/cancel']]
    ]);
  });

  it('lists the operations of a GraphQL API under its queries then its modifications, and a path called by the verb QUERY under no group', () => {
    expect(operationGroups(label, [
      { operation: 'MUTATION addReview', key: 'MUTATION addReview', group: null }, { operation: 'QUERY film', key: 'QUERY film', group: null },
      { operation: 'QUERY /films', key: 'QUERY /films', group: null }
    ]).map(group => [group.name, group.operations.map(operation => operation.path)])).toEqual([
      ['ui.operations.noGroup', ['/films']], ['ui.graphql.queries', ['film']], ['ui.graphql.mutations', ['addReview']]
    ]);
  });

  it('names the methods of a gRPC service in place of « Sans groupe »', () => {
    const groups = operationGroups(label, [{ operation: 'CreateRefund', key: 'CreateRefund', group: null }], 'ui.grpc.methods');
    expect(groups.map(group => [group.name, group.operations.map(one => [one.verb, one.path])])).toEqual([['ui.grpc.methods', [[null, 'CreateRefund']]]]);
  });

  // EP-001-S24 (AC-02, Q2): the tab « Exemples » groups the examples of every operation, with the lines of its page.
  it('groups the examples of the API by operation, each titled by its verb and its path, in Foundry\'s order', () => {
    const reviewed: OperationExample = {
      example: 'refund-25-eur', kind: 'nominal', status: null, technique: 'nominal', origins: [], reviewedBy: 'Inès Garnier',
      reviewedAt: null, deliveredAt: '2026-12-08T16:00:00Z', verified: false, lastTest: null
    };
    const groups = examplesByOperation(label, code => code, [
      { operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements', examples: { reviewed: [reviewed], automatic: [], allVerified: false } },
      { operation: 'payments.capture', key: 'POST /payments/{paymentId}/capture', group: 'paiements',
        examples: { reviewed: [], automatic: [{ ...reviewed, example: 'capture-full', reviewedBy: null }], allVerified: false } }
    ]);
    expect(groups.map(group => [group.operation, group.verb, group.path, group.reviewed.map(line => line.name), group.automatic.map(line => line.name)])).toEqual([
      ['refunds.create', 'POST', '/refunds', ['refund-25-eur'], []],
      ['payments.capture', 'POST', '/payments/{paymentId}/capture', [], ['capture-full']]
    ]);
    expect(examplesByOperation(label, code => code, undefined)).toEqual([]);
  });

  // EP-001-S24 (AC-03, Q1): the tab « Qualité » writes the dated summary of the audit and the divergences of the API, then
  // those of each operation, as Foundry counted them: dated facts, never a score nor a verdict.
  it('writes the audit and the divergences of the API, then those of each operation, as Foundry counted them', () => {
    const facts = qualityFacts(label, {
      audit: { errors: 2, warnings: 5, auditedAt: '2026-12-09T10:20:00Z', failedAt: null },
      divergences: {
        api: { breaking: 1, nonBreaking: 2, accepted: 1, checkedAt: '2026-12-09T10:00:00Z', ageMinutes: 40 },
        operations: [{ operation: 'refunds.create', key: 'POST /refunds', breaking: 1, nonBreaking: 0, accepted: 0 }]
      }
    });
    expect(facts.audit?.startsWith('ui.catalogue.audit.summary|ui.catalogue.audit.errors.many|2|ui.catalogue.audit.warnings.many|5|')).toBe(true);
    expect(facts.divergences?.startsWith('ui.catalogue.divergences.checked|')).toBe(true);
    expect(facts.observed).toBe(true);
    expect(facts.operations).toEqual([
      { key: 'POST /refunds', operation: 'refunds.create', verb: 'POST', path: '/refunds', breaking: '1', nonBreaking: '0', accepted: '0' }
    ]);
  });

  it('says no traffic was observed and that the API was never audited, with no row of operation', () => {
    expect(qualityFacts(label, { audit: null, divergences: null })).toEqual({
      audit: 'ui.catalogue.audit.notYet', divergences: 'ui.catalogue.divergences.notObserved', observed: false, operations: []
    });
  });

  // Foundry audits and confronts with the traffic the OpenAPI contracts alone: a dash, as « Qualité » of the catalogue, never
  // « pas encore audité » nor « pas de trafic observé ».
  it.each(['EVENT', 'GRAPHQL', 'GRPC'])('gives neither audit, traffic nor divergences to an API served as %s, which Foundry never reads them of', protocol => {
    const page = { protocol, owner: { kind: 'team' as const, teams: ['payments-team'] }, version: 'v1', verifiedAt: null, stale: false,
      traffic: { observed: 0, operations: 3, countedAt: local(2026, 12, 9, 8, 30), ageMinutes: 120, stale: true },
      audit: { errors: null, warnings: null, auditedAt: null, failedAt: null }, divergences: null };
    expect(qualityFacts(label, page)).toEqual({ audit: null, divergences: null, observed: false, operations: [] });
    expect(cardFacts(label, page).filter(fact => ['traffic', 'audit'].includes(fact.key)).map(fact => [fact.detail, fact.stale])).toEqual([[null, false], [null, false]]);
  });

  // EP-001-S23 (AC-03, FR-301): a field the version in force added carries that version, matched by its place and its
  // name; another field of the same name elsewhere carries none.
  it('marks with its version each field the version in force added, by its place and its name', () => {
    const added = { version: '3.0.0', fields: [{ place: 'body', name: 'metadata' }, { place: 'query', name: 'dryRun' }] };
    const fields = [field({ name: 'metadata' }), field({ name: 'metadata', place: 'query' }), field({ name: 'dryRun', place: 'query' }), field({ name: 'amount' })];
    expect(fieldRows(label, fields, null, added).map(row => [row.key, row.added])).toEqual([
      ['body metadata', 'v3.0.0'], ['query metadata', null], ['query dryRun', 'v3.0.0'], ['body amount', null]]);
    expect(fieldRows(label, fields, null, null).map(row => row.added)).toEqual([null, null, null, null]);
  });

  // EP-001-S23 (AC-01): the card of the API, as the mock-up lists it; the version alone when Foundry knows no repository,
  // « pas encore compté » and « pas encore de passe » before Foundry counted or passed.
  it('lists the card of the API: owner, contract, traffic, audit and last pass', () => {
    const facts = cardFacts(french, {
      owner: { kind: 'team', teams: ['payments-team'] }, version: '2.3.0', repository: 'acme/payments-contracts',
      traffic: { observed: 14, operations: 14, countedAt: local(2026, 12, 9, 8, 30), ageMinutes: 120, stale: true },
      audit: { errors: 0, warnings: 2, auditedAt: local(2026, 12, 9, 10, 20), failedAt: null }, verifiedAt: local(2026, 12, 9, 10, 40), stale: false
    });
    expect(facts.map(one => [one.key, one.term, one.stale])).toEqual([
      ['owner', 'ui.operations.card.owner', false], ['contract', 'ui.operations.card.contract', false], ['traffic', 'ui.operations.card.traffic', true],
      ['audit', 'ui.operations.card.audit', false], ['updated', 'ui.operations.card.updated', false]]);
    expect(facts.map(one => one.detail).slice(0, 3)).toEqual([
      'payments-team', 'ui.operations.card.contractLine', '14 opérations observées sur 14 · comptes du 2026-12-09 08:30 · vu il y a 2 h · ancienne']);
    expect(cardFacts(label, { owner: { kind: 'team', teams: ['payments-team'] }, version: '2.3.0', repository: 'acme/payments-contracts', verifiedAt: null, stale: false })[1]?.detail)
      .toBe('ui.operations.card.contractLine|acme/payments-contracts|v2.3.0');
    const unknown = cardFacts(label, { owner: { kind: 'common', teams: [] }, version: '1.3.0', verifiedAt: null, stale: true });
    expect(unknown.map(one => one.detail)).toEqual([
      'ui.catalogue.owner.common', 'v1.3.0', 'ui.operations.card.notCounted', 'ui.catalogue.audit.notYet', 'ui.operations.card.notPassed']);
    expect(unknown.map(one => one.stale)).toEqual([false, false, false, false, true]);
  });

  // EP-001-S23 (AC-02): the divergences of the operation, dated as those of its API, never « conforme »; « pas de trafic
  // observé » when the API or the operation was not observed.
  it('writes the divergences of the operation, dated as those of its API, or that no traffic was observed', () => {
    const page = { divergences: {
      api: { breaking: 1, nonBreaking: 2, accepted: 1, checkedAt: '2026-12-09T10:00:00Z', ageMinutes: 40 },
      operations: [{ operation: 'payments.capture', key: 'POST /payments/{paymentId}/capture', breaking: 1, nonBreaking: 2, accepted: 1 }]
    } };
    expect(operationDivergencesText(label, page, { key: 'POST /payments/{paymentId}/capture' }))
      .toBe('ui.catalogue.divergences.checked|ui.catalogue.divergences.accepted.one|ui.catalogue.divergences.counts|ui.catalogue.divergences.breaking.one|1|ui.catalogue.divergences.nonBreaking.many|2|1|ui.catalogue.verified|ui.catalogue.age.minutes|40');
    expect(operationDivergencesText(label, page, { key: 'POST /refunds', traffic: null }))
      .toBe('ui.catalogue.divergences.checked|ui.catalogue.divergences.none|ui.catalogue.verified|ui.catalogue.age.minutes|40');
    const notObserved = { observed: false, calls: 0, countedAt: '2026-12-09T10:00:00Z', ageMinutes: 40, stale: false, fields: [], consumers: [], unidentified: 0 };
    expect(operationDivergencesText(label, page, { key: 'POST /refunds', traffic: notObserved })).toBe('ui.catalogue.divergences.notObserved');
    expect(operationDivergencesText(label, { divergences: null }, { key: 'POST /refunds' })).toBe('ui.catalogue.divergences.notObserved');
    expect(operationDivergencesText(label, {}, { key: 'POST /refunds' })).toBe('ui.catalogue.divergences.notObserved');
  });
});

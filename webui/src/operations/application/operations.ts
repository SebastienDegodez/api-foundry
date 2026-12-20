// The page of an API and of one of its operations (FR-103, FR-105, NFR-03) as pure functions: what Karim reads of the
// fields of a request, of their types and of the rules of the contract. Every fact (which fields, which type, which
// bound) is Foundry's, read in the contract of the version in force: the page only writes them in the person's language,
// never as the contract writes them (« entier », not « integer »).
import type { AddedFields, ApiOperationExamples, ApiPage, ApiTraffic, CatalogueOwner, FieldBound, FieldType, OperationEntry, OperationExample, OperationExamples, OperationField, OperationPage, OperationTraffic } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { ageText, dayAndTime, versionText } from '../../shared/kernel/written';
import { auditText, divergencesText } from '../../shared/kernel/apiFacts';

// The kinds of the contract the page names; any other one, or none, is written « type non précisé ».
const KINDS = ['string', 'integer', 'number', 'boolean', 'object', 'array'];

function kindText(label: Label, type: FieldType): string {
  if (!type.kind || !KINDS.includes(type.kind)) {
    return label('ui.operations.type.unknown');
  }
  if (type.kind !== 'array') {
    return label(`ui.operations.type.${type.kind}`);
  }
  return type.items && KINDS.includes(type.items) ? label(`ui.operations.type.array.${type.items}`) : label('ui.operations.type.array');
}

// The type of a field as the person reads it: its kind (« tableau de chaînes » for an array of strings), then the unit
// the contract gives (« entier en centimes »), then its format (« chaîne, date »).
export function fieldTypeText(label: Label, type: FieldType): string {
  const kind = kindText(label, type);
  const withUnit = type.unit ? label('ui.operations.type.unit', kind, type.unit) : kind;
  return type.format ? label('ui.operations.type.format', withUnit, type.format) : withUnit;
}

// A number of the contract as the person reads it, its thousands grouped and its decimal mark in their language
// (« 99 999 999 », « 0,01 » in French); a number written otherwise (« 1e3 ») is shown as the contract writes it.
export function numberText(label: Label, written: string): string {
  const parts = /^(-?)(\d+)(?:\.(\d+))?$/.exec(written);
  if (!parts) {
    return written;
  }
  const [, sign, whole, decimals] = parts;
  const digits = whole ?? '';
  const separator = label('ui.operations.number.group');
  const grouped = [...digits].map((digit, index) => ((digits.length - index) % 3 === 0 && index > 0 ? separator + digit : digit)).join('');
  return sign + grouped + (decimals ? label('ui.operations.number.decimal') + decimals : '');
}

function boundsText(label: Label, minimum: FieldBound | null, maximum: FieldBound | null): string[] {
  if (minimum && maximum && !minimum.exclusive && !maximum.exclusive) {
    return [label('ui.operations.rule.between', numberText(label, minimum.value), numberText(label, maximum.value))];
  }
  const lower = minimum ? [label(minimum.exclusive ? 'ui.operations.rule.above' : 'ui.operations.rule.atLeast', numberText(label, minimum.value))] : [];
  const upper = maximum ? [label(maximum.exclusive ? 'ui.operations.rule.below' : 'ui.operations.rule.atMost', numberText(label, maximum.value))] : [];
  return [...lower, ...upper];
}

// A count the contract bounds (a length, a number of items): between, at least or at most.
function countText(label: Label, key: string, least: number | null, most: number | null): string[] {
  if (least !== null && most !== null) {
    return [label(`${key}.between`, least, most)];
  }
  if (least !== null) {
    return [label(`${key}.atLeast`, least)];
  }
  return most !== null ? [label(`${key}.atMost`, most)] : [];
}

// The rules of a field, as the contract gives them: required or optional first, then its values, its bounds, its length,
// its pattern and its number of items (« requis · de 1 à 99 999 999 »).
export function ruleText(label: Label, field: OperationField): string {
  const rules = field.rules;
  return [
    label(field.required ? 'ui.operations.required' : 'ui.operations.optional'),
    ...(rules.values.length > 0 ? [label('ui.operations.rule.values', rules.values.join(', '))] : []),
    ...boundsText(label, rules.minimum, rules.maximum),
    ...countText(label, 'ui.operations.rule.length', rules.minLength, rules.maxLength),
    ...(rules.pattern ? [label('ui.operations.rule.pattern', rules.pattern)] : []),
    ...countText(label, 'ui.operations.rule.items', rules.minItems, rules.maxItems)
  ].join(label('ui.operations.separator'));
}

// A field the version in force added carries that version, « v3.0.0 » (EP-001-S23, FR-301); none otherwise.
export type FieldRow = { key: string; name: string; place: string | null; type: string; rule: string; seen: string | null; added: string | null };

// The cell of a field in the column « Vu dans le trafic » (EP-001-S11, FR-103, NFR-02): the calls it appears in out of
// those of the operation, « 1 102 sur 1 284 appels », « 0 sur 1 284 appels » for a field no call carried, as Foundry
// counted them; « non compté » for a field the counts do not cover (a parameter, a field of the items of an array). None
// when the operation was not observed, or before Foundry counted its traffic: the column is not shown.
function seenText(label: Label, field: OperationField, traffic: OperationTraffic | null | undefined): string | null {
  if (!traffic?.observed) {
    return null;
  }
  const counted = field.place === 'body' ? traffic.fields.find(seen => seen.name === field.name) : undefined;
  return counted
    ? label(traffic.calls === 1 ? 'ui.operations.traffic.calls.one' : 'ui.operations.traffic.calls.many',
      numberText(label, String(counted.calls)), numberText(label, String(traffic.calls)))
    : label('ui.operations.traffic.notCounted');
}

// One row per field, in the order Foundry gave them (the parameters, then the body): a parameter says where it is sent
// (« chemin », « requête », « en-tête »), a field of the body is named alone (« billing.city »); with, once the operation
// was observed, the calls of the traffic it appears in; one the version in force added, with that version.
export function fieldRows(label: Label, fields: OperationField[], traffic?: OperationTraffic | null, added?: AddedFields | null): FieldRow[] {
  const version = added ? versionText(added.version) : null;
  return fields.map(field => ({
    key: `${field.place} ${field.name}`,
    name: field.name,
    place: field.place === 'body' ? null : label(`ui.operations.place.${field.place}`),
    type: fieldTypeText(label, field.type),
    rule: ruleText(label, field),
    seen: seenText(label, field, traffic),
    added: added?.fields.some(one => one.place === field.place && one.name === field.name) ? version : null
  }));
}

// A count of traffic dated as Foundry dated it (NFR-03): « … · comptes du 2026-12-09 08:30 · vu il y a 2 h », followed by
// « · ancienne » strictly beyond the threshold of the instance.
function datedText(label: Label, text: string, traffic: Pick<OperationTraffic, 'countedAt' | 'ageMinutes' | 'stale'>): string {
  const dated = label('ui.operations.traffic.dated', text, dayAndTime(traffic.countedAt)?.join(' ') ?? '', ageText(label, traffic.ageMinutes));
  return traffic.stale ? label('ui.operations.stale', dated) : dated;
}

// The traffic of the operation above its fields (EP-001-S11): « 1 284 appels de recette · comptes du … · vu il y a 2 h »,
// or « opération non observée · comptes du … » when no call of it was counted, a dated fact and never an alert; none
// before Foundry counted its traffic.
export function operationTrafficText(label: Label, traffic: OperationTraffic | null | undefined): string | null {
  if (!traffic) {
    return null;
  }
  const calls = traffic.observed
    ? label(traffic.calls === 1 ? 'ui.operations.traffic.observed.one' : 'ui.operations.traffic.observed.many', numberText(label, String(traffic.calls)))
    : label('ui.operations.traffic.notObserved');
  return datedText(label, calls, traffic);
}

// The services seen calling the operation (EP-003-S01, FR-303, NFR-02), as Foundry counted them: one line per service in
// Foundry's order, « checkout-service · 1 284 appels », then the calls of no named caller, « appelant non identifié · 40
// appels », or « aucun consommateur vu dans le trafic »; dated « vu le 2026-12-09 à 10:20 », followed by « · ancienne »
// strictly beyond the threshold. Names and numbers only, never an alert; none before Foundry counted the traffic.
export type ConsumerLines = { lines: string[]; seen: string; stale: boolean };

function callsLine(label: Label, name: string, calls: number): string {
  return label(calls === 1 ? 'ui.operations.consumers.calls.one' : 'ui.operations.consumers.calls.many', name, numberText(label, String(calls)));
}

export function consumerLines(label: Label, traffic: OperationTraffic | null | undefined): ConsumerLines | null {
  if (!traffic) {
    return null;
  }
  const named = traffic.consumers.map(consumer => callsLine(label, consumer.service, consumer.calls));
  const lines = traffic.unidentified > 0 ? [...named, callsLine(label, label('ui.operations.consumers.unidentified'), traffic.unidentified)] : named;
  const seen = label('ui.operations.consumers.seen', ...(dayAndTime(traffic.countedAt) ?? ['', '']));
  return {
    lines: lines.length > 0 ? lines : [label('ui.operations.consumers.none')],
    seen: traffic.stale ? label('ui.operations.stale', seen) : seen,
    stale: traffic.stale
  };
}

// The form of a count of operations: « 0 opération », « 1 opération », « 2 opérations ».
const PLURAL = ['zero', 'one', 'many'];

// The operations of the API observed, on its card (EP-001-S11): « 12 opérations observées sur 14 · comptes du … · vu il
// y a 2 h »; none before Foundry counted its traffic.
export function apiTrafficText(label: Label, traffic: ApiTraffic | null | undefined): string | null {
  return traffic ? datedText(label, label(`ui.operations.traffic.card.${PLURAL[Math.min(traffic.observed, 2)]}`, traffic.observed, traffic.operations), traffic) : null;
}

// The verb and the path of an operation, as the menu and the title of the mock-up show them (« POST » in a chip, then
// « /refunds »); a key that does not start with a verb is its path alone.
// An operation of an Events API (EP-001-S24, Q4) is named by its direction then its channel, as Microcks serves it
// (« SUBSCRIBE orders/created »): its chip reads « SUB » or « PUB », as the mock-up draws them, and it is an event.
export type VerbAndPath = { verb: string | null; path: string; event?: boolean };

const EVENT_VERBS: Record<string, string> = { PUBLISH: 'PUB', SUBSCRIBE: 'SUB' };

export function verbAndPath(key: string): VerbAndPath {
  const parts = /^([A-Z]+) (\S.*)$/.exec(key);
  if (!parts) {
    return { verb: null, path: key };
  }
  const verb = parts[1] ?? '';
  const event = EVENT_VERBS[verb];
  return event ? { verb: event, path: parts[2] ?? key, event: true } : { verb, path: parts[2] ?? key };
}

export type MenuEntry = OperationEntry & VerbAndPath;
export type OperationGroup = { name: string; operations: MenuEntry[] };

// The operations of the API by their group (the first tag of the contract), in the order Foundry listed them; those of
// no group come last, under « Sans groupe », and the operations Événements of no group under « Événements » (EP-001-S24).
export function operationGroups(label: Label, operations: OperationEntry[]): OperationGroup[] {
  const named = new Map<string, MenuEntry[]>();
  const ungrouped: MenuEntry[] = [];
  const events: MenuEntry[] = [];
  for (const entry of operations) {
    const operation = { ...entry, ...verbAndPath(entry.key) };
    if (operation.group !== null) {
      named.set(operation.group, [...(named.get(operation.group) ?? []), operation]);
      continue;
    }
    (operation.event ? events : ungrouped).push(operation);
  }
  const groups = [...named].map(([name, grouped]) => ({ name, operations: grouped }));
  return [
    ...groups,
    ...(ungrouped.length > 0 ? [{ name: label('ui.operations.noGroup'), operations: ungrouped }] : []),
    ...(events.length > 0 ? [{ name: label('ui.operations.events'), operations: events }] : [])
  ];
}

function ownerText(label: Label, owner: CatalogueOwner): string {
  if (owner.kind === 'unknown') {
    return label('ui.catalogue.owner.unknown');
  }
  return owner.kind === 'team' ? owner.teams.join(', ') : label('ui.catalogue.owner.common');
}

// The card of the API: its owner as the catalogue names it, and its version in force (« payments-team · version 2.3.0 »).
export function cardLine(label: Label, api: Pick<ApiPage, 'owner' | 'version'>): string {
  return label('ui.operations.card.line', ownerText(label, api.owner), api.version);
}

// The card of the API on the page of an operation (EP-001-S23, FR-102, NFR-03), as the mock-up lists it: its owner, its
// contract (the bound repository that carries it and its version in force, « acme/payments-contracts · v2.3.0 », the
// version alone when Foundry knows no repository), its operations observed in the traffic, dated, the dated summary of
// its last audit, and the date of the last pass, « ancienne » once stale. Facts only, never a verdict.
export type CardFact = { key: string; term: string; detail: string; stale: boolean };

export function cardFacts(label: Label, page: Pick<ApiPage, 'owner' | 'version' | 'repository' | 'traffic' | 'audit' | 'verifiedAt' | 'stale'>): CardFact[] {
  const version = versionText(page.version);
  const fact = (key: string, detail: string, stale = false): CardFact => ({ key, term: label(`ui.operations.card.${key}`), detail, stale });
  return [
    fact('owner', ownerText(label, page.owner)),
    fact('contract', page.repository ? label('ui.operations.card.contractLine', page.repository, version) : version),
    fact('traffic', apiTrafficText(label, page.traffic) ?? label('ui.operations.card.notCounted'), page.traffic?.stale ?? false),
    fact('audit', auditText(label, page.audit)),
    fact('updated', verifiedText(label, page) ?? label('ui.operations.card.notPassed'), page.stale)
  ];
}

// The contract / traffic divergences of the operation on the card of its fields (EP-001-S23, FR-102, NFR-02, NFR-03), as
// Foundry counted them at the last pass and dated as those of its API: « 0 écart contrat / trafic · vérifié il y a 2 h »,
// its divergences counted, those its team accepted apart, or « pas de trafic observé » when the API or the operation was
// not observed. Never « conforme », never a verdict.
export function operationDivergencesText(label: Label, page: Pick<ApiPage, 'divergences'>, operation: Pick<OperationPage, 'key' | 'traffic'>): string {
  const api = page.divergences?.api;
  if (!api || operation.traffic?.observed === false) {
    return divergencesText(label, null);
  }
  const counted = page.divergences?.operations.find(one => one.key === operation.key);
  return divergencesText(label, { ...api, breaking: counted?.breaking ?? 0, nonBreaking: counted?.nonBreaking ?? 0, accepted: counted?.accepted ?? 0 });
}

// The date of the last pass in the person's time (NFR-03), « vérifié le 2026-12-09 10:40 », « · ancienne » once Foundry
// finds it beyond the threshold of the instance; none before the first pass.
export function verifiedText(label: Label, page: Pick<ApiPage, 'verifiedAt' | 'stale'>): string | null {
  const verified = dayAndTime(page.verifiedAt);
  if (!verified) {
    return null;
  }
  const text = label('ui.operations.verified', verified.join(' '));
  return page.stale ? label('ui.operations.stale', text) : text;
}

// One example of the operation as the page writes it (EP-001-S07, FR-104, NFR-02): its name, « nominal » or « erreur 422 »
// (« erreur » when Foundry knows no status), its technique, the provenance of its values by their kinds of origin (never
// a value), then its standing with « relu par Inès Garnier le 2026-12-08 » for an example a person reviewed, or with the
// day it was delivered for one the team's rule accepted. Its standing follows what Foundry says of its last test in
// Microcks (EP-001-S13), never deciding « vérifié » itself: « vérifié », with the badge « ✓ Rejoué dans Microcks » and
// « Rejoué dans Microcks le 2026-12-08 », for a verified example; « relu et livré · dernier test échoué le … » for a
// reviewed one whose last test failed; « relu et livré » for one no test replayed; « accepté par la règle automatique, non
// relu · rejoué dans Microcks » for one of the team's rule whose last test passed, « accepté par la règle automatique, non
// relu » otherwise.
export type ExampleLine = {
  key: string;
  name: string;
  kind: string;
  technique: string;
  provenance: string;
  standing: string;
  by: string;
  verified: boolean;
  badge: string | null;
  replayed: string | null;
  // The name of its tab: its name, and its status for an error, « montant-trop-eleve · 422 » (EP-001-S22).
  tab: string;
  // Its request and its response, as Microcks imported them from the example delivered, never reformatted (EP-001-S22).
  exchange: ExampleExchangeView | null;
};

// The request and the response of an example as its tab shows them: their titles, « Requête » and « Réponse · 201 », and
// their bodies as written; « (vide) » for an empty body.
export type ExampleExchangeView = { requestTitle: string; request: string; responseTitle: string; response: string };

// The title of the examples of the operation and the line under it (EP-001-S13, AC-maquette-2): « Exemples vérifiés »
// with « 2 exemples · chacun rejoué dans Microcks » once Foundry says every reviewed example is verified; otherwise
// « Exemples relus et livrés », with « 1 sur 3 vérifiés dans Microcks » when some are, nothing when none is.
export type ExampleLines = { title: string; subtitle: string | null; reviewed: ExampleLine[]; automatic: ExampleLine[] };

function exampleKindText(label: Label, example: OperationExample): string {
  if (example.kind === 'nominal') {
    return label('ui.operations.examples.nominal');
  }
  return example.status ? label('ui.operations.examples.error', example.status) : label('ui.operations.examples.errorUnknown');
}

function provenanceText(label: Label, origins: string[]): string {
  if (origins.length === 1 && origins[0] === 'traffic') {
    return label('ui.operations.examples.trafficValues');
  }
  return origins.length > 0
    ? label('ui.operations.examples.provenance', origins.map(kind => label(`ui.origin.kind.${kind}`)).join(', '))
    : label('ui.operations.examples.noProvenance');
}

function reviewerText(label: Label, example: OperationExample): string {
  const day = dayAndTime(example.reviewedAt)?.[0];
  return day ? label('ui.operations.examples.reviewedBy', example.reviewedBy, day) : label('ui.operations.examples.reviewedByUndated', example.reviewedBy);
}

function reviewedStanding(label: Label, example: OperationExample): string {
  if (example.verified) {
    return label('ui.operations.examples.verified');
  }
  const failedOn = example.lastTest?.outcome === 'failed' ? dayAndTime(example.lastTest.at)?.[0] : undefined;
  return failedOn ? label('ui.operations.examples.reviewedLastFailed', failedOn) : label('ui.operations.examples.reviewed');
}

function automaticStanding(label: Label, example: OperationExample): string {
  return label(example.lastTest?.outcome === 'passed' ? 'ui.operations.examples.automaticReplayed' : 'ui.operations.examples.automatic');
}

function bodyText(label: Label, body: string | null): string {
  return body ? body : label('ui.operations.examples.emptyBody');
}

function exchangeOf(label: Label, example: OperationExample): ExampleExchangeView | null {
  const exchange = example.exchange;
  if (!exchange) {
    return null;
  }
  return {
    requestTitle: label('ui.operations.examples.request'),
    request: bodyText(label, exchange.request),
    responseTitle: exchange.status ? label('ui.operations.examples.response', exchange.status) : label('ui.operations.examples.responseUnknown'),
    response: bodyText(label, exchange.response)
  };
}

function tabText(label: Label, example: OperationExample): string {
  return example.kind === 'error' && example.status ? label('ui.operations.examples.tab', example.example, example.status) : example.example;
}

function lineOf(label: Label, technique: (code: string) => string, example: OperationExample, reviewed: boolean): ExampleLine {
  const verified = reviewed && example.verified;
  const replayedOn = verified ? dayAndTime(example.lastTest?.at)?.[0] : undefined;
  return {
    key: example.example,
    name: example.example,
    kind: exampleKindText(label, example),
    technique: label('ui.operations.examples.technique', technique(example.technique)),
    provenance: provenanceText(label, example.origins),
    standing: reviewed ? reviewedStanding(label, example) : automaticStanding(label, example),
    by: reviewed ? reviewerText(label, example) : label('ui.operations.examples.delivered', dayAndTime(example.deliveredAt)?.[0] ?? ''),
    verified,
    badge: verified ? label('ui.operations.examples.replayedBadge') : null,
    replayed: replayedOn ? label('ui.operations.examples.replayedOn', replayedOn) : null,
    tab: tabText(label, example),
    exchange: exchangeOf(label, example)
  };
}

function examplesSubtitle(label: Label, examples: OperationExamples | null | undefined): string | null {
  const reviewed = examples?.reviewed ?? [];
  if (examples?.allVerified) {
    const count = reviewed.length;
    return count === 1 ? label('ui.operations.examples.allReplayed.one', count) : label('ui.operations.examples.allReplayed.many', count);
  }
  const verified = reviewed.filter(example => example.verified).length;
  return verified > 0 ? label('ui.operations.examples.someVerified', verified, reviewed.length) : null;
}

// The examples of the operation in Foundry's order, under their title: those a person reviewed, then apart those the team's
// rule accepted; none before Foundry answered them.
export function exampleLines(label: Label, technique: (code: string) => string, examples: OperationExamples | null | undefined): ExampleLines {
  return {
    title: label(examples?.allVerified ? 'ui.operations.examples.verifiedTitle' : 'ui.operations.examples'),
    subtitle: examplesSubtitle(label, examples),
    reviewed: (examples?.reviewed ?? []).map(example => lineOf(label, technique, example, true)),
    automatic: (examples?.automatic ?? []).map(example => lineOf(label, technique, example, false))
  };
}

// The examples of each operation of the API, for its tab « Exemples » (EP-001-S24, FR-104, Q2): one group per operation
// that has one, in Foundry's order, titled by its verb and path, with the same lines as the page of an operation.
export type OperationExamplesGroup = { key: string; operation: string } & VerbAndPath & ExampleLines;

export function examplesByOperation(label: Label, technique: (code: string) => string, examples: ApiOperationExamples[] | undefined): OperationExamplesGroup[] {
  return (examples ?? []).map(group => ({
    key: group.key,
    operation: group.operation,
    ...verbAndPath(group.key),
    ...exampleLines(label, technique, group.examples)
  }));
}

// The quality of the API, for its tab « Qualité » (EP-001-S24, FR-102, Q1): the dated summary of its last audit, never
// its detail, and its contract / traffic divergences, dated, then those of each operation that has one, counted by
// Foundry. Dated facts only: no score, no verdict.
export type DivergenceRow = { key: string; operation: string; breaking: string; nonBreaking: string; accepted: string } & VerbAndPath;
export type QualityFacts = { audit: string; divergences: string; observed: boolean; operations: DivergenceRow[] };

export function qualityFacts(label: Label, page: Pick<ApiPage, 'audit' | 'divergences'>): QualityFacts {
  const divergences = page.divergences?.api;
  return {
    audit: auditText(label, page.audit),
    divergences: divergencesText(label, divergences),
    observed: Boolean(divergences?.checkedAt),
    operations: (page.divergences?.operations ?? []).map(operation => ({
      key: operation.key,
      operation: operation.operation,
      ...verbAndPath(operation.key),
      breaking: numberText(label, String(operation.breaking)),
      nonBreaking: numberText(label, String(operation.nonBreaking)),
      accepted: numberText(label, String(operation.accepted))
    }))
  };
}

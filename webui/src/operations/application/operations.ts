// The page of an API and of one of its operations (FR-103, FR-105, NFR-03) as pure functions: what Karim reads of the
// fields of a request, of their types and of the rules of the contract. Every fact (which fields, which type, which
// bound) is Foundry's, read in the contract of the version in force: the page only writes them in the person's language,
// never as the contract writes them (« entier », not « integer »).
import type { ApiPage, CatalogueOwner, FieldBound, FieldType, OperationEntry, OperationExample, OperationExamples, OperationField } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { dayAndTime } from '../../shared/kernel/written';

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
  const grouped = (whole ?? '').replace(/\B(?=(\d{3})+(?!\d))/g, label('ui.operations.number.group'));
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

export type FieldRow = { key: string; name: string; place: string | null; type: string; rule: string };

// One row per field, in the order Foundry gave them (the parameters, then the body): a parameter says where it is sent
// (« chemin », « requête », « en-tête »), a field of the body is named alone (« billing.city »).
export function fieldRows(label: Label, fields: OperationField[]): FieldRow[] {
  return fields.map(field => ({
    key: `${field.place} ${field.name}`,
    name: field.name,
    place: field.place === 'body' ? null : label(`ui.operations.place.${field.place}`),
    type: fieldTypeText(label, field.type),
    rule: ruleText(label, field)
  }));
}

// The verb and the path of an operation, as the menu and the title of the mock-up show them (« POST » in a chip, then
// « /refunds »); a key that does not start with a verb is its path alone.
export type VerbAndPath = { verb: string | null; path: string };

export function verbAndPath(key: string): VerbAndPath {
  const parts = /^([A-Z]+) (\S.*)$/.exec(key);
  return parts ? { verb: parts[1] ?? null, path: parts[2] ?? key } : { verb: null, path: key };
}

export type MenuEntry = OperationEntry & VerbAndPath;
export type OperationGroup = { name: string; operations: MenuEntry[] };

// The operations of the API by their group (the first tag of the contract), in the order Foundry listed them; those of
// no group come last, under « Sans groupe ».
export function operationGroups(label: Label, operations: OperationEntry[]): OperationGroup[] {
  const named = new Map<string, MenuEntry[]>();
  const ungrouped: MenuEntry[] = [];
  for (const entry of operations) {
    const operation = { ...entry, ...verbAndPath(entry.key) };
    if (operation.group === null) {
      ungrouped.push(operation);
      continue;
    }
    named.set(operation.group, [...(named.get(operation.group) ?? []), operation]);
  }
  const groups = [...named].map(([name, grouped]) => ({ name, operations: grouped }));
  return ungrouped.length > 0 ? [...groups, { name: label('ui.operations.noGroup'), operations: ungrouped }] : groups;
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
// a value), then « relu et livré » with « relu par Inès Garnier le 2026-12-08 » for an example a person reviewed, or
// « accepté par la règle automatique, non relu » with the day it was delivered for one the team's rule accepted.
export type ExampleLine = { key: string; name: string; kind: string; technique: string; provenance: string; standing: string; by: string };

export type ExampleLines = { reviewed: ExampleLine[]; automatic: ExampleLine[] };

function exampleKindText(label: Label, example: OperationExample): string {
  if (example.kind === 'nominal') {
    return label('ui.operations.examples.nominal');
  }
  return example.status ? label('ui.operations.examples.error', example.status) : label('ui.operations.examples.errorUnknown');
}

function provenanceText(label: Label, origins: string[]): string {
  return origins.length > 0
    ? label('ui.operations.examples.provenance', origins.map(kind => label(`ui.origin.kind.${kind}`)).join(', '))
    : label('ui.operations.examples.noProvenance');
}

function reviewerText(label: Label, example: OperationExample): string {
  const day = dayAndTime(example.reviewedAt)?.[0];
  return day ? label('ui.operations.examples.reviewedBy', example.reviewedBy, day) : label('ui.operations.examples.reviewedByUndated', example.reviewedBy);
}

function lineOf(label: Label, technique: (code: string) => string, example: OperationExample, reviewed: boolean): ExampleLine {
  return {
    key: example.example,
    name: example.example,
    kind: exampleKindText(label, example),
    technique: label('ui.operations.examples.technique', technique(example.technique)),
    provenance: provenanceText(label, example.origins),
    standing: label(reviewed ? 'ui.operations.examples.reviewed' : 'ui.operations.examples.automatic'),
    by: reviewed ? reviewerText(label, example) : label('ui.operations.examples.delivered', dayAndTime(example.deliveredAt)?.[0] ?? '')
  };
}

// The examples of the operation in Foundry's order: those a person reviewed, then apart those the team's rule accepted;
// none before Foundry answered them.
export function exampleLines(label: Label, technique: (code: string) => string, examples: OperationExamples | null | undefined): ExampleLines {
  return {
    reviewed: (examples?.reviewed ?? []).map(example => lineOf(label, technique, example, true)),
    automatic: (examples?.automatic ?? []).map(example => lineOf(label, technique, example, false))
  };
}

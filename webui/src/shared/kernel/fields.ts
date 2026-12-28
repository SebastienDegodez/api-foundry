// The fields of a request as the person reads them (FR-103), shared by the page of an operation of the internal portal and
// that of the « Portail partenaires » (FR-607): the type of a field, a number of the contract and its rules, in the person's
// language, never as the contract writes them (« entier », not « integer »).
import type { FieldBound, FieldRules, FieldType, OperationField } from './foundry';
import type { Label } from './labels';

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

// What the contract expects of one value: its values, its bounds, its length (« de 1 à 99 999 999 »).
export function valueRules(label: Label, rules: FieldRules): string[] {
  return [
    ...(rules.values.length > 0 ? [label('ui.operations.rule.values', rules.values.join(', '))] : []),
    ...boundsText(label, rules.minimum, rules.maximum),
    ...countText(label, 'ui.operations.rule.length', rules.minLength, rules.maxLength)
  ];
}

// The rules of a field, as the contract gives them: required or optional first, then its values, its bounds, its length,
// its pattern and its number of items (« requis · de 1 à 99 999 999 »).
export function ruleText(label: Label, field: OperationField): string {
  const rules = field.rules;
  return [
    label(field.required ? 'ui.operations.required' : 'ui.operations.optional'),
    ...valueRules(label, rules),
    ...(rules.pattern ? [label('ui.operations.rule.pattern', rules.pattern)] : []),
    ...countText(label, 'ui.operations.rule.items', rules.minItems, rules.maxItems)
  ].join(label('ui.operations.separator'));
}


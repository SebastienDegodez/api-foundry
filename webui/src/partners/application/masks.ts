// What the owner team of an API masks from every partner company (FR-602), as pure functions: the words of a mask, the
// journal that holds the masks beside the openings, and the choice of what may still be masked. Foundry decides what may be
// masked and writes what the partners see; the page only writes what it answers.
import type { MaskableField, MaskableOperation, MaskableParts, PartnerMask, PartnerMaskMove, PartnerOpenings } from '../../shared/kernel/foundry';
import { labelOf, type Label, type Labels } from '../../shared/kernel/labels';
import { maskText } from '../../shared/kernel/partnerMasks';
import { dayAndTime } from '../../shared/kernel/written';
import type { PartnerOpeningsGateway } from './PartnersGateway';
import { decisionLines, type DecisionLine } from './partners';

// Masks a part of the API, or lifts its mask: only an administrator of its owner team may, Foundry refuses anyone else.
export function decidePartnerMask(gateway: PartnerOpeningsGateway, name: string, move: PartnerMaskMove): Promise<PartnerOpenings> {
  return gateway.maskFromPartners(name, move);
}

// The fields and the examples that may still be masked in one operation of the API.
export function readMaskableParts(gateway: PartnerOpeningsGateway, name: string, operation: string): Promise<MaskableParts> {
  return gateway.maskableParts(name, operation);
}

export type MaskLine = {
  key: string;
  // « internalRiskScore de payments.get (réponse 200) ».
  text: string;
  // What the owner team must know of it: absent from the contract in force, or a field now required; none while it hides its part.
  note: string | null;
  // « Lever le masque de internalRiskScore de payments.get (réponse 200) », and the move it makes.
  action: string;
  lift: MaskDecision;
};

// What a person decides of a part of the API, the mask it is about and the move it makes: enough to say it once it is done.
export type MaskDecision = { mask: PartnerMask; move: PartnerMaskMove };

// « methods.delete est masqué aux partenaires. », « Le masque de methods.delete est levé. ».
export function decisionText(labels: Labels, { mask, move }: MaskDecision): string {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  return label(move.masked ? 'ui.partners.mask.done.masking' : 'ui.partners.mask.done.lifting', maskText(label, mask));
}

// How many texts of the contract at least one company does not read, for what is masked or a name it may not read; nothing when each reads them all.
export function withheldText(labels: Labels, { withheld }: PartnerOpenings): string | null {
  return withheld === 0 ? null : labelOf(labels, 'ui.partners.masks.withheld', withheld);
}

// How many of the breaking changes it published a company does not read whole; nothing when each is.
export function guidesWithheldText(labels: Labels, { guidesWithheld }: PartnerOpenings): string | null {
  return guidesWithheld === 0 ? null : labelOf(labels, 'ui.partners.guides.withheld', guidesWithheld);
}

// The masks in force, in the order they were put.
export function maskLines(labels: Labels, openings: PartnerOpenings): MaskLine[] {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  return openings.masks.map(({ mask, standing }) => {
    const text = maskText(label, mask);
    return {
      key: keyOf(mask),
      text,
      note: standing === 'hiding' ? null : label(`ui.partners.mask.${standing}`, mask.name),
      action: label('ui.partners.mask.lift', text),
      lift: { mask, move: { operation: mask.operation, field: mask.field ?? undefined, example: mask.example ?? undefined, masked: false } }
    };
  });
}

function keyOf(mask: PartnerMask): string {
  return [mask.operation, mask.field?.place, mask.field?.status, mask.field?.path, mask.example].join(' ');
}

// « Inès · masque methods.delete · 2026-12-14 10:05 », in the person's time zone.
function maskDecisionLines(labels: Labels, openings: PartnerOpenings): DecisionLine[] {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  return openings.maskDecisions.map(({ at, by, kind, mask }) => ({
    key: `${at} ${kind} ${keyOf(mask)} ${by}`,
    text: label(`ui.partners.mask.decision.${kind}`, by, maskText(label, mask), dayAndTime(at)?.join(' ') ?? at)
  }));
}

// The journal of the API, its openings and its masks together, the most recent first; an opening before a mask of the same instant.
export function journalLines(labels: Labels, openings: PartnerOpenings): DecisionLine[] {
  const dated = [
    ...decisionLines(labels, openings).map((line, index) => ({ line, at: openings.decisions[index]!.at })),
    ...maskDecisionLines(labels, openings).map((line, index) => ({ line, at: openings.maskDecisions[index]!.at }))
  ];
  dated.sort((one, other) => Date.parse(other.at) - Date.parse(one.at));
  return dated.map(({ line }) => line);
}

export type MaskChoice = { value: string; text: string };
// A part of the chosen operation: what it reads as, and whether a request requires it, so that it cannot be masked.
export type MaskPart = MaskChoice & { disabled: boolean };
export type MaskPartGroup = { name: string; parts: MaskPart[] };

// The whole operation, the first choice.
export const WHOLE = 'operation';

export function operationChoices(openings: PartnerOpenings): MaskChoice[] {
  return openings.maskable.map(({ operation, name }) => ({ value: operation, text: name === operation ? operation : `${name} · ${operation}` }));
}

// The fields of the request, those of each response by its status, then the examples of an operation, a group for each that has any.
export function partGroups(labels: Labels, operation: MaskableParts): MaskPartGroup[] {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const fields = operation.fields.map((entry, index) => ({ entry, index }));
  const statuses = [...new Set(operation.fields.map(({ field }) => field.status))];
  return [
    ...statuses.map(status => ({
      name: status === null ? label('ui.partners.mask.part.request') : label('ui.partners.mask.part.response', status),
      parts: fields.filter(({ entry }) => entry.field.status === status).map(({ entry, index }) => fieldPart(label, entry, index))
    })),
    ...(operation.examples.length === 0 ? [] : [{
      name: label('ui.partners.mask.part.examples'),
      parts: operation.examples.map((example, index) => ({ value: `example ${index}`, text: example, disabled: false }))
    }])
  ];
}

function fieldPart(label: Label, { field, required }: MaskableField, index: number): MaskPart {
  const placed = field.place === 'body' || field.place === 'response'
    ? field.path : label('ui.partners.mask.part.placed', field.path, label(`ui.operations.place.${field.place}`));
  return { value: `field ${index}`, text: required ? label('ui.partners.mask.part.required', placed) : placed, disabled: required };
}

// The decision that masks the part chosen of an operation: the whole of it until its parts are read.
export function maskDecision({ operation, name }: MaskableOperation, parts: MaskableParts | null, part: string): MaskDecision {
  const [kind, index] = part.split(' ');
  const field = kind === 'field' ? parts?.fields[Number(index)]?.field : undefined;
  const example = kind === 'example' ? parts?.examples[Number(index)] : undefined;
  return { mask: { operation, name, field: field ?? null, example: example ?? null }, move: { operation, field, example, masked: true } };
}

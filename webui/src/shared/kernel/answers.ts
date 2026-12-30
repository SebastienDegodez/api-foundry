// The responses of an operation as the person reads them (FR-103), shared by the page of an operation of the internal portal
// and that of the « Portail partenaires »: each status with what the contract says of it, what it carries, and its fields.
import { fieldTypeText, ruleText } from './fields';
import type { FieldType, OperationAnswer, OperationField } from './foundry';
import type { Label } from './labels';
import { meaningView, type MeaningView } from './meanings';

export type AnswerRow = { name: string; type: string; rule: string; meaning: MeaningView };
// A field of a message of gRPC has a number too, which none other has.
export type FieldRow = AnswerRow & { number?: number };
export type AnswerLine = {
  status: string;
  description: string | null;
  // « objet », « Liste, chaque élément : objet », « Aucun contenu », or that Foundry could not read it.
  content: string;
  rows: AnswerRow[];
  // Whether its fields show before the person asks: the first successful response that has any.
  opened: boolean;
};
// The responses, or the sentence that stands for them: the contract declares none, or the next pass will read them.
export type AnswersView = { lines: AnswerLine[]; note: string | null };

function contentText(label: Label, readable: boolean, type: FieldType | null): string {
  if (!readable) {
    return label('ui.operations.answers.unread');
  }
  if (!type) {
    return label('ui.operations.answers.empty');
  }
  return shapeText(label, type);
}

// What a content is: « objet », or « Liste, chaque élément : objet ».
export function shapeText(label: Label, type: FieldType): string {
  return type.kind === 'array'
    ? label('ui.operations.answers.list', fieldTypeText(label, { kind: type.items, items: null, format: null, unit: null })) : fieldTypeText(label, type);
}

// The rows of a table of fields, in the order Foundry gave them.
export function contractRows(label: Label, fields: OperationField[]): AnswerRow[] {
  return fields.map(field => ({ name: field.name, type: fieldTypeText(label, field.type), rule: ruleText(label, field), meaning: meaningView(label, field) }));
}

// None for an operation of which Foundry knows no response, not even their statuses.
export function answersView(label: Label, operation: { answers?: OperationAnswer[] | null; responses?: string[] | null }): AnswersView | null {
  if (!operation.answers) {
    return operation.responses ? { lines: [], note: label('ui.operations.answers.unknown') } : null;
  }
  const first = operation.answers.find(answer => answer.status.startsWith('2') && answer.fields.length > 0);
  return {
    lines: operation.answers.map(answer => ({
      status: answer.status,
      description: answer.description || null,
      content: contentText(label, answer.readable, answer.type),
      rows: contractRows(label, answer.fields),
      opened: answer === first
    })),
    note: operation.answers.length === 0 ? label('ui.operations.answers.none') : null
  };
}

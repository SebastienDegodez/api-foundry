// What the contract says of a field beside its type and its rules, as the person reads it (P1.3), shared by the page of an
// operation of the internal portal and that of the « Portail partenaires »: its description as written, its default value and
// its example, and that it is deprecated. What the contract does not say is not written.
import type { OperationField } from './foundry';
import type { Label } from './labels';

export type MeaningView = {
  // « Abandonné », beside the name of the field.
  deprecated: string | null;
  // Its description, then « Par défaut : EUR » and « Exemple du contrat : USD ».
  description: string | null;
  values: string[];
};

export function meaningView(label: Label, { meaning }: Pick<OperationField, 'meaning'>): MeaningView {
  const value = (key: string, written: string | undefined) => (written === undefined ? [] : [label(key, written)]);
  return {
    deprecated: meaning?.deprecated ? label('ui.operations.meaning.deprecated') : null,
    description: meaning?.description ?? null,
    values: [...value('ui.operations.meaning.default', meaning?.default), ...value('ui.operations.meaning.example', meaning?.example)]
  };
}

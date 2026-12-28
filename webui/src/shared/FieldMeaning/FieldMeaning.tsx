import type { Label } from '../kernel/labels';
import type { MeaningView } from '../kernel/meanings';
import { FoldedText } from '../FoldedText/FoldedText';
import './FieldMeaning.css';

export type FieldMeaningProps = { label: Label; meaning: MeaningView; columns: number };

// The line under a field of a table: what the contract says of it, its default value and its example; nothing when it says nothing.
export const FieldMeaning = ({ label, meaning, columns }: FieldMeaningProps) => meaning.description === null && meaning.values.length === 0 ? null : (
  <tr className="field-meaning">
    <td colSpan={columns}>
      {meaning.description === null ? null : <FoldedText label={label} text={meaning.description} />}
      {meaning.values.map(value => <FoldedText key={value} label={label} text={value} />)}
    </td>
  </tr>
);

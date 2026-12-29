import { Fragment } from 'react';
import type { AnswerRow } from '../kernel/answers';
import type { Label } from '../kernel/labels';
import { FieldMeaning } from '../FieldMeaning/FieldMeaning';
import { FieldName } from '../FieldName/FieldName';

export type FieldTableProps = { label: Label; name: string; rows: AnswerRow[] };

// The fields of what a contract describes: each with its type and its rules, then what the contract says of it.
export const FieldTable = ({ label, name, rows }: FieldTableProps) => (
  <table aria-label={name}>
    <thead>
      <tr>
        <th scope="col">{label('ui.operations.field')}</th>
        <th scope="col">{label('ui.operations.type')}</th>
        <th scope="col">{label('ui.operations.rule')}</th>
      </tr>
    </thead>
    <tbody>
      {rows.map(row => (
        <Fragment key={row.name}>
          <tr>
            <th scope="row"><FieldName name={row.name} deprecated={row.meaning.deprecated} /></th>
            <td className="type">{row.type}</td>
            <td className="rule">{row.rule}</td>
          </tr>
          <FieldMeaning label={label} meaning={row.meaning} columns={3} />
        </Fragment>
      ))}
    </tbody>
  </table>
);

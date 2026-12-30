import { Fragment } from 'react';
import type { FieldRow } from '../kernel/answers';
import type { Label } from '../kernel/labels';
import { FieldMeaning } from '../FieldMeaning/FieldMeaning';
import { FieldName } from '../FieldName/FieldName';

export type FieldTableProps = { label: Label; name: string; rows: FieldRow[]; numbered?: boolean };

// The fields of what a contract describes: each with its type and its rules, then what the contract says of it; first its number, when the table is numbered.
export const FieldTable = ({ label, name, rows, numbered = false }: FieldTableProps) => (
  <table aria-label={name}>
    <thead>
      <tr>
        {numbered ? <th scope="col">{label('ui.grpc.number')}</th> : null}
        <th scope="col">{label('ui.operations.field')}</th>
        <th scope="col">{label('ui.operations.type')}</th>
        <th scope="col">{label('ui.operations.rule')}</th>
      </tr>
    </thead>
    <tbody>
      {rows.map(row => (
        <Fragment key={row.name}>
          <tr>
            {numbered ? <td className="number">{row.number}</td> : null}
            <th scope="row"><FieldName name={row.name} deprecated={row.meaning.deprecated} /></th>
            <td className="type">{row.type}</td>
            <td className="rule">{row.rule}</td>
          </tr>
          <FieldMeaning label={label} meaning={row.meaning} columns={numbered ? 4 : 3} />
        </Fragment>
      ))}
    </tbody>
  </table>
);

import { Fragment } from 'react';
import type { Label } from '../../../shared/kernel/labels';
import { FieldMeaning } from '../../../shared/FieldMeaning/FieldMeaning';
import { FieldName } from '../../../shared/FieldName/FieldName';
import type { GrpcValuesView } from '../../application/grpc';
import { ChoiceChips } from '../ChoiceChips/ChoiceChips';

type GrpcEnumerationChoiceProps = { label: Label; choices: GrpcValuesView[]; shown: GrpcValuesView; choose: (key: string) => void };

// The lists of values the messages of a method name: the one the person chooses, each value with its number and what the contract says of it.
export const GrpcEnumerationChoice = ({ label, choices, shown, choose }: GrpcEnumerationChoiceProps) => (
  <section className="card" aria-labelledby="grpc-enumerations">
    <h4 id="grpc-enumerations">{label('ui.grpc.enumerations')}</h4>
    {choices.length > 1 ? <ChoiceChips group="grpc-enumeration" legend={label('ui.grpc.enumerations.choose')} choices={choices} chosen={shown.key} choose={choose} /> : null}
    <h5>{shown.name}</h5>
    {shown.description ? <p className="note">{shown.description}</p> : null}
    <table aria-label={label('ui.grpc.valuesOf', shown.name)}>
      <thead>
        <tr>
          <th scope="col">{label('ui.grpc.number')}</th>
          <th scope="col">{label('ui.grpc.value')}</th>
        </tr>
      </thead>
      <tbody>
        {shown.rows.map(row => (
          <Fragment key={row.name}>
            <tr>
              <td className="number">{row.number}</td>
              <th scope="row"><FieldName name={row.name} deprecated={row.meaning.deprecated} /></th>
            </tr>
            <FieldMeaning label={label} meaning={row.meaning} columns={2} />
          </Fragment>
        ))}
      </tbody>
    </table>
  </section>
);

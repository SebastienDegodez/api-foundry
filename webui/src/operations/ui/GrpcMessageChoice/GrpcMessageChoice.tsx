import type { Label } from '../../../shared/kernel/labels';
import { FieldTable } from '../../../shared/FieldTable/FieldTable';
import type { GrpcFlowView, GrpcMessageView } from '../../application/grpc';
import { ChoiceChips } from '../ChoiceChips/ChoiceChips';

type GrpcMessageChoiceProps = { label: Label; group: string; flow: GrpcFlowView; shown: GrpcMessageView | null; choose: (key: string) => void };

// What a method takes or gives: the message the person chooses among it and those its fields name, what the contract says of it, its fields
// by their number, and the numbers it no longer uses; in their place, why a type has no field to show.
export const GrpcMessageChoice = ({ label, group, flow, shown, choose }: GrpcMessageChoiceProps) => (
  <section className="card" aria-labelledby={group}>
    <h4 id={group}>{flow.title}</h4>
    {flow.note ? <p className="note">{flow.note}</p> : null}
    {flow.choices.length > 1 ? <ChoiceChips group={`${group}-message`} legend={label('ui.grpc.choose')} choices={flow.choices} chosen={shown?.key} choose={choose} /> : null}
    {flow.leftOut ? <p className="note">{flow.leftOut}</p> : null}
    {shown ? (
      <>
        <h5>{shown.name}</h5>
        {shown.description ? <p className="note">{shown.description}</p> : null}
        {shown.deprecated ? <p className="warned">{shown.deprecated}</p> : null}
        {shown.rows.length > 0 ? <FieldTable label={label} name={label('ui.grpc.fieldsOf', shown.name)} rows={shown.rows} numbered /> : <p className="note">{label('ui.grpc.noField')}</p>}
        {shown.leftOut ? <p className="note">{shown.leftOut}</p> : null}
        {shown.reserved ? <p className="note">{shown.reserved}</p> : null}
      </>
    ) : null}
  </section>
);

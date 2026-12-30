import type { Label } from '../../../shared/kernel/labels';
import { FieldTable } from '../../../shared/FieldTable/FieldTable';
import type { TypesView, TypeView } from '../../application/graphQl';
import { ChoiceChips } from '../ChoiceChips/ChoiceChips';

type GraphQlTypeChoiceProps = { label: Label; group: string; types: TypesView; shown: TypeView | null; choose: (key: string) => void };

// The type the person chooses among those a GraphQL operation gives or takes, what the schema says of it, then its fields; what is not
// shown is counted.
export const GraphQlTypeChoice = ({ label, group, types, shown, choose }: GraphQlTypeChoiceProps) => shown === null ? null : (
  <>
    {types.choices.length > 1 ? <ChoiceChips group={group} legend={label('ui.graphql.choose')} choices={types.choices} chosen={shown.key} choose={choose} /> : null}
    {types.leftOut ? <p className="left-out">{types.leftOut}</p> : null}
    <h5>{shown.name}</h5>
    {shown.description ? <p className="type-text">{shown.description}</p> : null}
    <FieldTable label={label} name={label('ui.graphql.fieldsOf', shown.name)} rows={shown.fields.rows} />
    {shown.fields.leftOut ? <p className="left-out">{shown.fields.leftOut}</p> : null}
  </>
);

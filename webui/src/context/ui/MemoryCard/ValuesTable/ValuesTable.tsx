import { ChangeButton } from '../../../../shared/ChangeButton/ChangeButton';
import type { ContextViewModel } from '../../useContextViewModel';

type Memory = NonNullable<ContextViewModel['zones']>['memory'];
type ValueRow = NonNullable<Memory['learned']>['rows'][number] & { dictionary?: string };

export type ValuesTableProps = {
  label: ContextViewModel['label'];
  id: string;
  labelledBy: string;
  valueHeading: string;
  // The column of the dictionary each value would go to, for the values seen in traffic.
  dictionaryHeading?: string;
  rows: ValueRow[];
};

// Values waiting to be promoted to a dictionary or discarded, with how many times they were seen.
export const ValuesTable = ({ label, id, labelledBy, valueHeading, dictionaryHeading, rows }: ValuesTableProps) => (
  <table id={id} aria-labelledby={labelledBy}>
    <thead>
      <tr>
        <th scope="col">{label('ui.context.memory.field')}</th>
        <th scope="col">{valueHeading}</th>
        <th scope="col">{label('ui.context.memory.seen')}</th>
        {dictionaryHeading === undefined ? null : <th scope="col">{dictionaryHeading}</th>}
        <th scope="col"><span className="hidden">{label('ui.context.memory.promote')}</span></th>
      </tr>
    </thead>
    <tbody>
      {rows.map(row => (
        <tr key={row.key}>
          <td className="field"><code>{row.field}</code></td>
          <td className="learned"><code>{row.value}</code></td>
          <td className="seen">{row.seen}</td>
          {dictionaryHeading === undefined ? null : <td className="dictionary"><code>{row.dictionary}</code></td>}
          <td className="actions">
            <ChangeButton className="secondary small" aria-label={row.promoteLabel} onClick={row.promote}>{label('ui.context.memory.promote')}</ChangeButton>
            {' '}<ChangeButton className="secondary small" aria-label={row.discardLabel} onClick={row.discard}>{label('ui.context.memory.discard')}</ChangeButton>
          </td>
        </tr>
      ))}
    </tbody>
  </table>
);

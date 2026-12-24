import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import type { ContextViewModel } from '../useContextViewModel';
import { DictionaryEditor } from './DictionaryEditor/DictionaryEditor';

type Zones = NonNullable<ContextViewModel['zones']>;

export type DictionariesCardProps = {
  label: ContextViewModel['label'];
  dictionaries: Zones['dictionaries'];
};

// The dictionaries of the team, and the editor of the one being edited.
export const DictionariesCard = ({ label, dictionaries }: DictionariesCardProps) => (
  <section className="card" aria-labelledby="dictionaries-heading">
    <h3 id="dictionaries-heading">{label('ui.context.dictionaries')}</h3>
    <table id="dictionaries" aria-labelledby="dictionaries-heading">
      <thead>
        <tr>
          <th scope="col">{label('ui.context.dictionary')}</th>
          <th scope="col">{label('ui.context.fields')}</th>
          <th scope="col">{label('ui.context.values')}</th>
          <th scope="col"><span className="hidden">{label('ui.context.edit')}</span></th>
        </tr>
      </thead>
      <tbody>
        {dictionaries.rows.map(row => (
          <tr key={row.name} className={row.selected ? 'selected' : undefined}>
            <td className="name"><code>{row.name}</code></td>
            <td className="field"><code>{row.field}</code></td>
            <td className="values">{row.values}</td>
            <td className="edit">
              <ChangeButton className="secondary small" aria-label={row.ariaLabel} aria-pressed={row.pressed} onClick={row.edit}>{label('ui.context.edit')}</ChangeButton>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
    {dictionaries.editor ? <DictionaryEditor label={label} editor={dictionaries.editor} /> : null}
  </section>
);

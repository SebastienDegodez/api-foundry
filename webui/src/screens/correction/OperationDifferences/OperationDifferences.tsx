import type { CompatibilityDifferencesViewModel } from '../useCompatibilityDifferencesViewModel';

export type OperationDifferencesProps = {
  label: CompatibilityDifferencesViewModel['label'];
  api: string;
  chips: CompatibilityDifferencesViewModel['chips'];
  block: CompatibilityDifferencesViewModel['blocks'][number];
};

// One operation: its title with the chip of its worst verdict, what it was read from and compared by, then each field
// that changes with its impact for the consumers.
export const OperationDifferences = ({ label, api, chips, block }: OperationDifferencesProps) => (
  <article className="operation" aria-label={block.operation}>
    <h3 className="title">
      <span className="api-chip"><span className="protocol">REST</span><span className="api">{api}</span></span>
      {' '}<code className="operation-name">{block.operation}</code>
      {' '}<span className={`verdict-chip ${block.verdict}`}>{block.text}</span>
    </h3>
    <div className="chips">
      <span className="chip">{chips.source} · <code>{chips.path}</code></span>
      {' '}<span className="chip">{chips.compared}</span>
      {' '}<span className="chip">{chips.version}</span>
    </div>
    <section className="card">
      <h4>{label('ui.differences.heading')}</h4>
      <table className="fields">
        <thead>
          <tr>
            <th scope="col">{label('ui.differences.column.field')}</th>
            <th scope="col">{label('ui.differences.column.contract')}</th>
            <th scope="col">{label('ui.differences.column.proposed')}</th>
            <th scope="col">{label('ui.differences.column.impact')}</th>
          </tr>
        </thead>
        <tbody>
          {block.rows.map(row => (
            <tr key={row.key}>
              <td className="field"><code>{row.field}</code></td>
              <td className="contract">{row.contract}</td>
              <td className="proposed">{row.proposed}</td>
              <td className={`impact ${row.verdict}`}>{row.text}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  </article>
);

import type { CompatibilityDifferencesViewModel } from './useCompatibilityDifferencesViewModel';

export type CompatibilityDifferencesViewProps = { viewModel: CompatibilityDifferencesViewModel };

// The field-level differences of a fixed contract (PRD §19, Détail d'un écart): markup only, everything it shows comes
// ready from the ViewModel.
export const CompatibilityDifferencesView = ({ viewModel: vm }: CompatibilityDifferencesViewProps) => {
  const { label } = vm;
  return (
    <section id="differences" className="differences" aria-labelledby="differences-heading">
      <nav className="crumbs" aria-label={label('ui.preview.crumbs')}>
        <button type="button" className="link" onClick={vm.audit}>{vm.crumb}</button> /{' '}
        <button type="button" className="link" onClick={vm.back}>{label('ui.preview.proposed')}</button> / {vm.api}
      </nav>
      <div className="zone-header">
        <div>
          <h2 id="differences-heading">{label('ui.differences.heading')}</h2>
          <p>{label('ui.differences.intro')}</p>
        </div>
        <div className="actions">
          <button type="button" onClick={vm.back}>{label('ui.differences.back')}</button>
        </div>
      </div>
      {vm.blocks.length === 0 ? <p id="differences-none" className="none">{vm.none}</p> : null}
      {vm.blocks.map(block => (
        <article key={block.operation} className="operation" aria-label={block.operation}>
          <h3 className="title">
            <span className="api-chip"><span className="protocol">REST</span><span className="api">{vm.api}</span></span>
            {' '}<code className="operation-name">{block.operation}</code>
            {' '}<span className={`verdict-chip ${block.verdict}`}>{block.text}</span>
          </h3>
          <div className="chips">
            <span className="chip">{vm.chips.source} · <code>{vm.chips.path}</code></span>
            {' '}<span className="chip">{vm.chips.compared}</span>
            {' '}<span className="chip">{vm.chips.version}</span>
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
      ))}
    </section>
  );
};

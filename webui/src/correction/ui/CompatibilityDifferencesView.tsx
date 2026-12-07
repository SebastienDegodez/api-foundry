import { OperationDifferences } from './OperationDifferences/OperationDifferences';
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
          <button type="button" className="secondary" onClick={vm.back}>{label('ui.differences.back')}</button>
        </div>
      </div>
      {vm.blocks.length === 0 ? <p id="differences-none" className="none">{vm.none}</p> : null}
      {vm.blocks.map(block => <OperationDifferences key={block.operation} label={label} api={vm.api} chips={vm.chips} block={block} />)}
    </section>
  );
};

// The way back from the page of an API (EP-001-S24): to the catalogue, and to the page of the API once an operation of it is open.
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';

export const ApiCrumbs = ({ vm }: { vm: OperationPageViewModel }) => {
  const inOperations = vm.tab === 'operations';
  return (
    <nav className="crumbs" aria-label={vm.label('ui.operations.title')}>
      <button type="button" className="link" onClick={vm.back}>{vm.label('ui.operations.catalogue')}</button>
      {' › '}
      {vm.chosen === null || !inOperations ? vm.name : <button type="button" className="link" onClick={vm.backToApi}>{vm.name}</button>}
      {inOperations && vm.operation?.group ? ` › ${vm.operation.group}` : null}
    </nav>
  );
};

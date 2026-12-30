import type { OperationGroup } from '../../application/operations';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { VerbChip } from '../VerbChip/VerbChip';

// The entry of an operation in the menu, which opens its page: its verb and its path, or the direction and the channel of an
// operation Événements.
export const ApiMenuItem = ({ vm, operation }: { vm: OperationPageViewModel; operation: OperationGroup['operations'][number] }) => (
  <button type="button" className="entry" title={operation.operation} aria-current={operation.operation === vm.chosen ? 'page' : undefined}
    onClick={() => vm.choose(operation.operation)}>
    <VerbChip verb={operation.verb} />{operation.verb ? ' ' : null}<span className="path">{operation.path}</span>
  </button>
);

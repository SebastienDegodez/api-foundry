import type { OperationGroup } from '../../application/operations';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { VerbChip } from '../VerbChip/VerbChip';

// The entry of an operation in the menu: a button that opens its page, or, for an operation Événements, its direction and
// its channel without link (EP-001-S24, Q4).
export const ApiMenuItem = ({ vm, operation }: { vm: OperationPageViewModel; operation: OperationGroup['operations'][number] }) => (
  operation.event ? (
    <span className="entry event" title={operation.operation}>
      <VerbChip verb={operation.verb} /> <span className="path">{operation.path}</span>
    </span>
  ) : (
    <button type="button" className="entry" title={operation.operation} aria-current={operation.operation === vm.chosen ? 'page' : undefined}
      onClick={() => vm.choose(operation.operation)}>
      <VerbChip verb={operation.verb} />{operation.verb ? ' ' : null}<span className="path">{operation.path}</span>
    </button>
  )
);

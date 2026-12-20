import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { ExampleItems } from '../ExampleItems/ExampleItems';
import { VerbChip } from '../VerbChip/VerbChip';

// « Exemples »: the examples of every operation of the API, grouped by operation, with the same lines as its page (Q2).
export const ApiExamplesTab = ({ vm }: { vm: OperationPageViewModel }) => {
  const { label } = vm;
  if (vm.examples.length === 0) {
    return <p className="empty">{label('ui.api.examples.none')}</p>;
  }
  return (
    <div className="examples-by-operation">
      {vm.examples.map((group, index) => (
        <section key={group.key} className="examples card" aria-labelledby={`examples-of-${index}`}>
          <h3 id={`examples-of-${index}`}>
            <VerbChip verb={group.verb} />{group.verb ? ' ' : null}<code className="path">{group.path}</code>
            {group.operation === group.key ? null : <span className="operation-name">{group.operation}</span>}
          </h3>
          <h4>{group.title}</h4>
          {group.subtitle ? <p className="subtitle">{group.subtitle}</p> : null}
          {group.reviewed.length === 0 ? null : <ul className="reviewed"><ExampleItems lines={group.reviewed} /></ul>}
          {group.automatic.length === 0 ? null : (
            <>
              <h5>{label('ui.operations.examples.automaticTitle')}</h5>
              <ul className="automatic"><ExampleItems lines={group.automatic} /></ul>
            </>
          )}
        </section>
      ))}
    </div>
  );
};

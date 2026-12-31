import { FieldTable } from '../../../shared/FieldTable/FieldTable';
import { CallText } from '../CallText/CallText';
import { GraphQlExamples } from '../GraphQlExamples/GraphQlExamples';
import { GraphQlTypeChoice } from '../GraphQlTypeChoice/GraphQlTypeChoice';
import type { GraphQlOperationViewModel } from '../useGraphQlOperationViewModel/useGraphQlOperationViewModel';
import './GraphQlOperationPanel.css';

// A query or a modification of a GraphQL API: what the schema says of it, its arguments, the type it gives and the fields of the one the
// person chooses, the examples of its mock, then its call, each text with its own button. What Foundry could not read is said in their
// place, and the examples stay beside: Microcks holds them.
export const GraphQlOperationPanel = ({ vm }: { vm: GraphQlOperationViewModel }) => {
  const { label, operation, type, input, copied } = vm;
  if (!operation) {
    return null;
  }
  if (operation.note) {
    const note = <p className="empty" role="status">{operation.note}</p>;
    return operation.mock ? <article className="operation graphql-operation">{note}<GraphQlExamples vm={vm} /></article> : note;
  }
  return (
    <article className="operation graphql-operation">
      {operation.description ? <p className="description">{operation.description}</p> : null}
      {operation.deprecated ? <p className="deprecated">{operation.deprecated}</p> : null}
      <section className="card" aria-labelledby="graphql-sent">
        <h4 id="graphql-sent">{label('ui.graphql.sent')}</h4>
        {operation.sent.rows.length === 0 ? <p className="empty">{label('ui.graphql.sent.none')}</p> : (
          <FieldTable label={label} name={label('ui.graphql.sent')} rows={operation.sent.rows} />
        )}
        {operation.sent.leftOut ? <p className="left-out">{operation.sent.leftOut}</p> : null}
      </section>
      {input ? (
        <section className="card" aria-labelledby="graphql-inputs">
          <h4 id="graphql-inputs">{label('ui.graphql.inputs')}</h4>
          <GraphQlTypeChoice label={label} group="graphql-input" types={operation.inputs} shown={input} choose={vm.chooseInput} />
        </section>
      ) : null}
      <section className="card" aria-labelledby="graphql-received">
        <h4 id="graphql-received">{label('ui.graphql.received')}</h4>
        <p className="result"><code>{operation.result.type}</code>{operation.result.facts.map(fact => <span key={fact}>{fact}</span>)}</p>
        <GraphQlTypeChoice label={label} group="graphql-type" types={operation.types} shown={type} choose={vm.chooseType} />
      </section>
      <GraphQlExamples vm={vm} />
      <section className="card" aria-labelledby="graphql-call">
        <h4 id="graphql-call">{label('ui.graphql.call')}</h4>
        <p className="call-text">{operation.callNote}</p>
        {operation.call.map(text => (
          <CallText key={text.key} text={text} copied={copied === text.key ? label('ui.graphql.call.copied') : ''} copy={vm.copy} />
        ))}
      </section>
    </article>
  );
};

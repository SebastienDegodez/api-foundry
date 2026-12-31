import { FieldTable } from '../../../shared/FieldTable/FieldTable';
import { GraphQlTypeChoice } from '../GraphQlTypeChoice/GraphQlTypeChoice';
import type { GraphQlOperationViewModel } from '../useGraphQlOperationViewModel/useGraphQlOperationViewModel';
import './GraphQlOperationPanel.css';

// A query or a modification of a GraphQL API: what the schema says of it, its arguments, the type it gives and the fields of the one the
// person chooses, then its call, each text with its own button. What Foundry could not read is said in their place.
export const GraphQlOperationPanel = ({ vm }: { vm: GraphQlOperationViewModel }) => {
  const { label, operation, type, input, copied } = vm;
  if (!operation) {
    return null;
  }
  if (operation.note) {
    return <p className="empty" role="status">{operation.note}</p>;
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
      <section className="card" aria-labelledby="graphql-call">
        <h4 id="graphql-call">{label('ui.graphql.call')}</h4>
        <p className="call-text">{operation.callNote}</p>
        {operation.call.map(text => (
          <figure key={text.key} aria-labelledby={`graphql-call-${text.key}`}>
            <figcaption>
              <span id={`graphql-call-${text.key}`}>{text.title}</span>
              <span className="copied" role="status">{copied === text.key ? label('ui.graphql.call.copied') : ''}</span>
              <button type="button" className="secondary small" onClick={() => vm.copy(text)}>{text.copy}</button>
            </figcaption>
            <pre><code>{text.text}</code></pre>
          </figure>
        ))}
      </section>
    </article>
  );
};

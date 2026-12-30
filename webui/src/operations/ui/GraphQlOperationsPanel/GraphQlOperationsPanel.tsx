import type { GraphQlOperationsViewModel } from '../useGraphQlOperationsViewModel/useGraphQlOperationsViewModel';
import './GraphQlOperationsPanel.css';

// The page of a GraphQL API before an operation is chosen: its queries, then its modifications, each with what the schema says of it,
// and the subscriptions, which Microcks does not simulate.
export const GraphQlOperationsPanel = ({ vm }: { vm: GraphQlOperationsViewModel }) => {
  const { label, operations } = vm;
  if (!operations) {
    return null;
  }
  return (
    <div className="graphql-operations operation">
      {operations.note ? <p className="empty" role="status">{operations.note}</p> : null}
      {operations.groups.map(group => (
        <section key={group.key} className="card" aria-labelledby={`graphql-${group.key}`}>
          <h4 id={`graphql-${group.key}`}>{group.title}</h4>
          <ul>
            {group.lines.map(line => (
              <li key={line.operation}>
                <button type="button" className="link" onClick={() => vm.choose(line.operation)}><code>{line.name}</code></button>
                {line.deprecated ? <span className="deprecated">{label('ui.graphql.deprecated')}</span> : null}
                {line.description ? <p>{line.description}</p> : null}
              </li>
            ))}
          </ul>
        </section>
      ))}
      {operations.subscriptions.length > 0 ? (
        <section className="card" aria-labelledby="graphql-subscriptions">
          <h4 id="graphql-subscriptions">{label('ui.graphql.subscriptions')}</h4>
          <p className="empty">{label('ui.graphql.subscriptions.text')}</p>
          <ul>
            {operations.subscriptions.map(name => <li key={name}><code>{name}</code></li>)}
          </ul>
        </section>
      ) : null}
    </div>
  );
};

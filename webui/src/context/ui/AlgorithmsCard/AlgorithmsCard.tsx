import type { ContextViewModel } from '../useContextViewModel';

export type AlgorithmsCardProps = {
  label: ContextViewModel['label'];
  algorithms: NonNullable<ContextViewModel['algorithms']>;
};

// The algorithms of the catalogue, with their state, and the switches that name nothing they could change.
export const AlgorithmsCard = ({ label, algorithms }: AlgorithmsCardProps) => (
  <section id="algorithms" className="card algorithms" aria-labelledby="algorithms-heading">
    <h3 id="algorithms-heading">{label('ui.context.algorithms.title')}</h3>
    <p className="intro">{label('ui.context.algorithms.intro')}</p>
    <table aria-labelledby="algorithms-heading">
      <thead>
        <tr>
          <th scope="col">{label('ui.context.algorithms.column.algorithm')}</th>
          <th scope="col">{label('ui.context.algorithms.column.what')}</th>
          <th scope="col">{label('ui.context.algorithms.column.version')}</th>
          <th scope="col">{label('ui.context.algorithms.column.on')}</th>
        </tr>
      </thead>
      <tbody>
        {algorithms.rows.map(row => (
          <tr key={row.key} className={`algorithm${row.state === 'off' ? ' disabled' : ''}`}>
            <td className="rule-name"><code>{row.algorithm}</code></td>
            <td>{row.description}</td>
            <td className="version">{row.version}</td>
            <td className="level">
              <input type="checkbox" checked={row.checked} disabled aria-label={row.ariaLabel} />
              {' '}<span className={`state ${row.state}`}>{row.stateText}</span>
            </td>
          </tr>
        ))}
        {algorithms.rows.length === 0 ? (
          <tr><td colSpan={4} className="empty">{label('ui.context.algorithms.none')}</td></tr>
        ) : null}
      </tbody>
    </table>
    {algorithms.warnings.length > 0 ? (
      <ul id="algorithm-warnings" className="warnings" role="status">
        {algorithms.warnings.map(warning => <li key={warning.key} className="warning">{warning.text}</li>)}
      </ul>
    ) : null}
  </section>
);

import type { ExampleLine } from '../../application/operations';

// The items of a list of examples, each with its badge once verified, its kind, technique, provenance, standing, the day
// of its last test once verified, and its reviewer.
export const ExampleItems = ({ lines }: { lines: ExampleLine[] }) => (
  <>
    {lines.map(line => (
      <li key={line.key} className={line.verified ? 'verified' : undefined}>
        <code className="name">{line.name}</code>
        {line.badge ? <span className="badge">{line.badge}</span> : null}
        <span className="kind">{line.kind}</span>
        <span className="technique">{line.technique}</span>
        <span className="provenance">{line.provenance}</span>
        <span className="standing">{line.standing}</span>
        {line.replayed ? <span className="replayed">{line.replayed}</span> : null}
        <span className="by">{line.by}</span>
      </li>
    ))}
  </>
);

// The « Fiabilité du catalogue » panel, under « Changements récents » as the mock-up draws it (EP-001-S20, FR-102, FR-104):
// each count Foundry gave over the whole catalogue, what it counts on the left, the count on the right. Read only; nothing
// shows before the first pass.
import type { ReliabilityLine } from '../../application/catalogue';

export type ReliabilityPanelProps = { title: string; lines: ReliabilityLine[] | null };

export const ReliabilityPanel = ({ title, lines }: ReliabilityPanelProps) => (lines ? (
  <aside id="catalogue-reliability" aria-labelledby="catalogue-reliability-title">
    <h3 id="catalogue-reliability-title">{title}</h3>
    <dl>
      {lines.map(line => (
        <div key={line.key}>
          <dt>{line.label}</dt>
          <dd>{line.value}</dd>
        </div>
      ))}
    </dl>
  </aside>
) : null);

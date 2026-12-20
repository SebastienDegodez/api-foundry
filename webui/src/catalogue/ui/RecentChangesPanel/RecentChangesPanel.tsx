// The « Changements récents » panel of the catalogue (FR-301, NFR-03): each comparison Foundry kept, the most recent
// first, after the chip of its verdict (« cassant », « compatible »), « acme-payments v2.4.1 → v3.0.0 · 1 cassant ·
// 2026-12-09 », with under it what the version proposed changes in one sentence (EP-001-S21); then the divergences no team
// accepted, after the chip « écart », « acme-orders · GET /orders/{id} · status : une valeur hors de son enum · 2026-12-08 »;
// each line opening the « Changements » page of its API.
// Read only; nothing shows before the catalogue is read.
import type { RecentChangeLine, RecentDivergenceLine } from '../../application/catalogue';

export type RecentChangesPanelProps = {
  title: string;
  lines: RecentChangeLine[] | null;
  divergences?: RecentDivergenceLine[] | null;
  empty: string | null;
  onOpen: (api: string) => void;
};

export const RecentChangesPanel = ({ title, lines, divergences = null, empty, onOpen }: RecentChangesPanelProps) => (
  <aside id="recent-changes" aria-labelledby="recent-changes-title">
    <h3 id="recent-changes-title">{title}</h3>
    {empty ? <p className="none">{empty}</p> : null}
    {(lines?.length ?? 0) + (divergences?.length ?? 0) > 0 ? (
      <ul>
        {(lines ?? []).map(line => (
          <li key={line.key} className={line.breaking ? 'breaking' : undefined}>
            <span className="verdict">{line.verdict}</span>
            <button type="button" className="link" onClick={() => onOpen(line.api)}>{line.text}</button>
            {line.said ? <p className="said">{line.said}</p> : null}
          </li>
        ))}
        {(divergences ?? []).map(line => (
          <li key={line.key} className="divergence">
            <span className="verdict">{line.verdict}</span>
            <button type="button" className="link" onClick={() => onOpen(line.api)}>{line.text}</button>
          </li>
        ))}
      </ul>
    ) : null}
  </aside>
);

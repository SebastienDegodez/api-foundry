// The « Changements récents » panel of the catalogue (FR-301, NFR-03): each comparison Foundry kept, the most recent
// first, after the chip of its verdict (« cassant », « compatible »), « acme-payments v2.4.1 → v3.0.0 · 1 cassant ·
// 2026-12-09 », each opening the « Changements » page of its API.
// Read only; nothing shows before the catalogue is read.
import type { RecentChangeLine } from '../../application/catalogue';

export type RecentChangesPanelProps = {
  title: string;
  lines: RecentChangeLine[] | null;
  empty: string | null;
  onOpen: (api: string) => void;
};

export const RecentChangesPanel = ({ title, lines, empty, onOpen }: RecentChangesPanelProps) => (
  <aside id="recent-changes" aria-labelledby="recent-changes-title">
    <h3 id="recent-changes-title">{title}</h3>
    {empty ? <p className="none">{empty}</p> : null}
    {lines && lines.length > 0 ? (
      <ul>
        {lines.map(line => (
          <li key={line.key} className={line.breaking ? 'breaking' : undefined}>
            <span className="verdict">{line.verdict}</span>
            <button type="button" className="link" onClick={() => onOpen(line.api)}>{line.text}</button>
          </li>
        ))}
      </ul>
    ) : null}
  </aside>
);

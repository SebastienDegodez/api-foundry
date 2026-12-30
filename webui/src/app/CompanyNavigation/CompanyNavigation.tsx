import type { PortalEntry } from '../../shared/application/navigation';
import type { Label } from '../../shared/kernel/labels';

export type CompanyNavigationProps = {
  label: Label;
  entries: PortalEntry[];
  onEntry: (screen: string) => void;
};

const MARKS: Record<string, string> = { agents: 'M3 5h10v8H3zM8 5V2.500M6 8.500v1M10 8.500v1' };

// What the whole company shares, in the top bar of every page: the catalogue and how to connect an agent.
export const CompanyNavigation = ({ label, entries, onEntry }: CompanyNavigationProps) => (
  <nav className="company" aria-label={label('ui.top.company')}>
    <ul>
      {entries.map(({ screen, text, current }) => (
        <li key={screen}>
          <button type="button" className={MARKS[screen] ? 'marked' : undefined} aria-current={current ? 'page' : undefined} onClick={() => onEntry(screen)}>
            {MARKS[screen] ? <svg viewBox="0 0 16 16" fill="none" stroke="currentColor" strokeWidth="1.4" strokeLinejoin="round" strokeLinecap="round" aria-hidden="true"><path d={MARKS[screen]} /></svg> : null}
            <span>{text}</span>
          </button>
        </li>
      ))}
    </ul>
  </nav>
);

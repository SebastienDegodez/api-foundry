export type CrumbsProps = { label: string; back: string; current: string; onBack: () => void };

// Where the screen sits: the screen it came from, to go back to, then this one.
export const Crumbs = ({ label, back, current, onBack }: CrumbsProps) => (
  <nav className="crumbs" aria-label={label}>
    <button type="button" className="link" onClick={onBack}>{back}</button> / {current}
  </nav>
);

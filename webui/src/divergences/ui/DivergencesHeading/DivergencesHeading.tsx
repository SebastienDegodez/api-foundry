import type { DivergencesViewModel } from '../useDivergencesViewModel';

export type DivergencesHeadingProps = Pick<DivergencesViewModel, 'label' | 'compare'>;

// The heading of the Contract vs traffic screen: its title, its intro and « Run comparison now » while the list is shown.
export const DivergencesHeading = ({ label, compare }: DivergencesHeadingProps) => (
  <header className="zone heading">
    <div className="intro">
      <h2>{label('ui.divergences.title')}</h2>
      <p>{label('ui.divergences.intro')}</p>
    </div>
    {compare ? (
      <button type="button" className="secondary compare" disabled={compare.disabled} onClick={compare.run}>{compare.text}</button>
    ) : null}
  </header>
);

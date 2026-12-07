import type { DivergencesViewModel } from '../useDivergencesViewModel';

export type DivergenceFiltersProps = {
  label: DivergencesViewModel['label'];
  filters: DivergencesViewModel['divergences']['filters'];
};

// The filters of the field divergences, breaking or not, above the list they filter.
export const DivergenceFilters = ({ label, filters }: DivergenceFiltersProps) => (
  <div id="divergence-filters" className="filters" role="group" aria-label={label('ui.divergences.filters')}>
    {filters.map(filter => (
      <button key={filter.choice} type="button" className="filter" aria-pressed={filter.pressed} onClick={filter.select}>
        {filter.text} <span className="count">{filter.count}</span>
      </button>
    ))}
  </div>
);

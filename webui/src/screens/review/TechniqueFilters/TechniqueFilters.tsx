import type { ReviewViewModel } from '../useReviewViewModel';

export type TechniqueFiltersProps = { filters: ReviewViewModel['filters']; label: ReviewViewModel['label'] };

// Zone 2: a filter per technique, with how many examples it holds.
export const TechniqueFilters = ({ filters, label }: TechniqueFiltersProps) => (
  <div className="filters" role="group" aria-label={label('ui.review.filters')}>
    {filters.map(filter => (
      <button key={filter.key} type="button" className="filter" aria-pressed={filter.pressed} onClick={filter.choose}>
        {filter.text} <span className="filter-count">{filter.count}</span>
      </button>
    ))}
  </div>
);

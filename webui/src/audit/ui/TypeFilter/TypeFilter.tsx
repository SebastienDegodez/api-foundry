import type { AuditViewModel } from '../useAuditViewModel';

export type TypeFilterProps = Pick<AuditViewModel, 'label' | 'types' | 'shown'>;

// The types of findings: one is pressed, and what it leaves is said again each time it changes.
export const TypeFilter = ({ label, types, shown }: TypeFilterProps) => (
  <div className="type-filter">
    {types.length > 0 ? (
      <div id="finding-types" className="types" role="group" aria-label={label('ui.audit.type')}>
        {types.map(type => (
          <button key={type.key} type="button" aria-pressed={type.chosen} onClick={type.choose}>{type.text}</button>
        ))}
      </div>
    ) : null}
    <p role="status">{shown}</p>
  </div>
);

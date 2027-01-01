import { ChangeButton } from '../../../../shared/ChangeButton/ChangeButton';
import type { ContractEvolutionsZone } from '../../useContractEvolutions/useContractEvolutions';
import type { OverviewViewModel } from '../../useOverviewViewModel';

export type DecideEvolutionProps = { id: string; zone: ContractEvolutionsZone; label: OverviewViewModel['label'] };

// The form keeps the reason as it is written: it is sent, and gone, with the decision.
export const DecideEvolution = ({ id, zone, label }: DecideEvolutionProps) => (
  <div className="decisions">
    <ChangeButton className="secondary small" disabled={zone.deciding} onClick={() => zone.accept(id)}>
      {label('ui.overview.contractEvolutions.accept')}
    </ChangeButton>
    <details>
      <summary>{label('ui.overview.contractEvolutions.reject')}</summary>
      <form
        onSubmit={event => {
          event.preventDefault();
          zone.reject(id, String(new FormData(event.currentTarget).get('reason')));
        }}
      >
        <label htmlFor={`rejection-${id}`}>{label('ui.overview.contractEvolutions.reject.reason')}</label>
        <textarea id={`rejection-${id}`} name="reason" rows={2} maxLength={2000} />
        <ChangeButton type="submit" className="secondary small" disabled={zone.deciding}>
          {label('ui.overview.contractEvolutions.reject.confirm')}
        </ChangeButton>
      </form>
    </details>
  </div>
);

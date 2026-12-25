// « Masqué aux partenaires » (FR-602), in the « Partenaires » tab of an API: what no partner sees, for its owner team « Lever le
// masque de methods.delete », and the choice of an operation, then of the whole of it, one of its fields or one of its
// examples, to « Masquer aux partenaires ». A button is not disabled while a move is sent, so that it keeps the focus: the
// ViewModel ignores it, and the status says when the move is done. A member of the owner team without the right sees the lifts
// disabled with the reason, and no form: Foundry gives them nothing to choose from. Every expression is a field of the ViewModel.
import type { FormEvent } from 'react';
import type { PartnerOpeningsViewModel } from '../usePartnerOpeningsViewModel/usePartnerOpeningsViewModel';
import './PartnerMasks.css';

export type PartnerMasksProps = { viewModel: PartnerOpeningsViewModel };

export const PartnerMasks = ({ viewModel: vm }: PartnerMasksProps) => {
  const { label, masking } = vm;
  const submit = (event: FormEvent) => {
    event.preventDefault();
    masking.mask();
  };
  return (
    <section id="partner-masks" aria-labelledby="partner-masks-title">
      <h3 id="partner-masks-title" ref={vm.headingNode} tabIndex={-1}>{label('ui.partners.masks')}</h3>
      <p className="intro">{label('ui.partners.masks.intro')}</p>
      <output>{vm.status}</output>
      {vm.masks.length === 0 ? <p className="none">{label('ui.partners.masks.none')}</p> : (
        <ul aria-labelledby="partner-masks-title">
          {vm.masks.map(mask => (
            <li key={mask.key}>
              <span className="masked">{mask.text}</span>
              {vm.changeable || vm.missingRight ? (
                <button type="button" className="secondary small" disabled={vm.missingRight !== null} aria-disabled={vm.busy}
                  aria-describedby={vm.missingRight ? 'api-partners-missing-right' : undefined} onClick={() => vm.lift(mask)}>{mask.action}</button>
              ) : null}
              {mask.note ? <span className="note">{mask.note}</span> : null}
            </li>
          ))}
        </ul>
      )}
      {vm.withheld ? <p className="withheld">{vm.withheld}</p> : null}
      {vm.guidesWithheld ? <p className="withheld">{vm.guidesWithheld}</p> : null}
      {vm.changeable && masking.operations.length === 0 ? <p className="none">{label('ui.partners.mask.nothing')}</p> : null}
      {vm.changeable && masking.operations.length > 0 ? (
        <form aria-labelledby="partner-masks-title" onSubmit={submit}>
          <label htmlFor="partner-mask-operation">{label('ui.partners.mask.operation')}</label>
          <select id="partner-mask-operation" className="foundry-select" value={masking.operation} disabled={vm.busy}
            onChange={event => masking.chooseOperation(event.target.value)}>
            {masking.operations.map(operation => <option key={operation.value} value={operation.value}>{operation.text}</option>)}
          </select>
          <label htmlFor="partner-mask-part">{label('ui.partners.mask.part')}</label>
          <select id="partner-mask-part" className="foundry-select" value={masking.part} disabled={vm.busy}
            onChange={event => masking.choosePart(event.target.value)}>
            <option value="operation">{label('ui.partners.mask.part.operation')}</option>
            {masking.groups.map(group => (
              <optgroup key={group.name} label={group.name}>
                {group.parts.map(part => <option key={part.value} value={part.value} disabled={part.disabled}>{part.text}</option>)}
              </optgroup>
            ))}
          </select>
          <button type="submit" className="primary small" ref={masking.submitNode} aria-disabled={vm.busy}>{label('ui.partners.mask.submit')}</button>
        </form>
      ) : null}
    </section>
  );
};

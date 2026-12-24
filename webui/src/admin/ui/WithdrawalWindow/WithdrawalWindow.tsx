// The window that confirms the withdrawal of a partner company (FR-603), over the page, which the browser leaves inert behind
// it: the focus starts on the button that gives it up and stays in it, Escape gives it up. Every expression is a field of the
// ViewModel.
import { useEffect, useRef } from 'react';
import type { PartnerCompanyWithdrawalViewModel } from '../usePartnerCompanyWithdrawal/usePartnerCompanyWithdrawal';
import './WithdrawalWindow.css';

export type WithdrawalWindowProps = { confirmation: PartnerCompanyWithdrawalViewModel };

export const WithdrawalWindow = ({ confirmation: vm }: WithdrawalWindowProps) => {
  const dialog = useRef<HTMLDialogElement>(null);
  const cancel = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    dialog.current?.showModal();
    cancel.current?.focus();
  }, []);
  return (
    <dialog ref={dialog} className="withdrawal-window" aria-labelledby="withdrawal-title" aria-describedby="withdrawal-loss"
      onCancel={event => { event.preventDefault(); vm.cancel(); }}>
      <h4 id="withdrawal-title">{vm.title}</h4>
      <p id="withdrawal-loss" className="loss">{vm.loss}</p>
      <p className="hint">{vm.consequence}</p>
      {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
      <p className="actions">
        <button ref={cancel} type="button" className="secondary" onClick={vm.cancel}>{vm.cancelLabel}</button>
        <button type="button" className="primary" aria-disabled={vm.withdrawing} onClick={vm.confirm}>{vm.title}</button>
      </p>
    </dialog>
  );
};

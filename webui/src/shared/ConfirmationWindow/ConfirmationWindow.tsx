// The window that confirms what cannot be undone (the withdrawal of a partner company, FR-603, the revocation of a personal token,
// A6.4), over the page, which the browser leaves inert behind it: the focus starts on the button that gives it up and stays in it,
// Escape gives it up. Every expression is a field of the ViewModel.
import { useEffect, useRef } from 'react';
import './ConfirmationWindow.css';

export type ConfirmationViewModel = {
  // « Retirer Lumen Bank », the title of the window and the name of the button that confirms.
  title: string;
  loss: string;
  consequence: string;
  cancelLabel: string;
  // While Foundry answers, the button does nothing more but keeps the focus.
  deciding: boolean;
  refusal: string | null;
  confirm: () => void;
  cancel: () => void;
};

export type ConfirmationWindowProps = { confirmation: ConfirmationViewModel };

export const ConfirmationWindow = ({ confirmation: vm }: ConfirmationWindowProps) => {
  const dialog = useRef<HTMLDialogElement>(null);
  const cancel = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    dialog.current?.showModal();
    cancel.current?.focus();
  }, []);
  return (
    <dialog ref={dialog} className="confirmation-window" aria-labelledby="confirmation-title" aria-describedby="confirmation-loss"
      onCancel={event => { event.preventDefault(); vm.cancel(); }}>
      <h4 id="confirmation-title">{vm.title}</h4>
      <p id="confirmation-loss" className="loss">{vm.loss}</p>
      <p className="hint">{vm.consequence}</p>
      {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
      <p className="actions">
        <button ref={cancel} type="button" className="secondary" onClick={vm.cancel}>{vm.cancelLabel}</button>
        <button type="button" className="primary" aria-disabled={vm.deciding} onClick={vm.confirm}>{vm.title}</button>
      </p>
    </dialog>
  );
};

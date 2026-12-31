import { useRef, type ReactNode } from 'react';
import type { Label } from '../../shared/kernel/labels';

export type MenuDialogProps = {
  label: Label;
  renderMenu: (close: () => void) => ReactNode;
};

const drawn = (path: string) => (
  <svg viewBox="0 0 16 16" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" aria-hidden="true"><path d={path} /></svg>
);

// On a narrow screen, the button of the top bar that opens the menu over the page: a modal window, which the browser keeps the focus
// in, closes on Escape and leaves for the button that opened it.
export const MenuDialog = ({ label, renderMenu }: MenuDialogProps) => {
  const dialog = useRef<HTMLDialogElement>(null);
  const close = () => dialog.current?.close();
  return (
    <>
      <button type="button" className="menu-opener" aria-label={label('ui.nav.menu')} aria-haspopup="dialog" onClick={() => dialog.current?.showModal()}>{drawn('M2 4h12M2 8h12M2 12h12')}</button>
      <dialog ref={dialog} className="menu-dialog" aria-label={label('ui.nav.menu')} closedby="any">
        <div className="content">
          <button type="button" className="close" aria-label={label('ui.nav.menu.close')} onClick={close}>{drawn('M4 4l8 8M12 4l-8 8')}</button>
          {renderMenu(close)}
        </div>
      </dialog>
    </>
  );
};

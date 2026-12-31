import { useEffect, useRef, useState, type ReactNode } from 'react';

export type PopoverProps = {
  id: string;
  className: string;
  // The name read for the button and for its panel; the text of the button when left out.
  name?: string | undefined;
  // Whether what the panel leads to is the page open.
  current?: boolean;
  button: ReactNode;
  // What the button opens; an entry that leads elsewhere closes it first.
  renderPanel: (close: () => void) => ReactNode;
};

// A button and the panel it opens under it. Escape closes the panel and gives the focus back to the button; a click or the
// focus elsewhere closes it and leaves the focus where the person put it.
export const Popover = ({ id, className, name, current = false, button, renderPanel }: PopoverProps) => {
  const [open, setOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  const opener = useRef<HTMLButtonElement>(null);
  const close = () => setOpen(false);
  useEffect(() => {
    if (!open) {
      return undefined;
    }
    const escaped = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpen(false);
        opener.current?.focus();
      }
    };
    // Through the shadow root of the element, the target of the event is the element itself: its path holds the panel.
    const pressed = (event: Event) => box.current && !event.composedPath().includes(box.current) && setOpen(false);
    document.addEventListener('keydown', escaped);
    document.addEventListener('pointerdown', pressed);
    return () => {
      document.removeEventListener('keydown', escaped);
      document.removeEventListener('pointerdown', pressed);
    };
  }, [open]);
  return (
    <div ref={box} className={`popover ${className}`} onBlur={event => {
      if (event.relatedTarget && !event.currentTarget.contains(event.relatedTarget)) {
        close();
      }
    }}>
      <button ref={opener} type="button" className="opener" aria-label={name} aria-current={current ? 'page' : undefined} aria-expanded={open} aria-controls={id} onClick={() => setOpen(!open)}>{button}</button>
      {open ? <div id={id} className="panel" role="group" aria-label={name}>{renderPanel(close)}</div> : null}
    </div>
  );
};

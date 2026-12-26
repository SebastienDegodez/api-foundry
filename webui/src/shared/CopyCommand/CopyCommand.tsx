// A command to copy as it is, with its own button, in a group named and described by the elements of these ids; its name
// is the child it is given when no title on the screen says it.
import type { ReactNode } from 'react';
import './CopyCommand.css';

type CopyCommandProps = { command: string; copyLabel: string; onCopy: (command: string) => void; namedBy: string; describedBy?: string; children?: ReactNode };

export const CopyCommand = ({ command, copyLabel, onCopy, namedBy, describedBy, children }: CopyCommandProps) => (
  <div className="copy-command" role="group" aria-labelledby={namedBy} aria-describedby={describedBy}>
    {children}
    <code>{command}</code>
    <button type="button" className="secondary small" onClick={() => onCopy(command)}>{copyLabel}</button>
  </div>
);

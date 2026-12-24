import { createContext, useContext, type ComponentProps } from 'react';

// The id of the text that says why the person changes nothing in the team space (a reader of it, A2.2); null when they may.
export const ReadOnlyReason = createContext<string | null>(null);

export type ChangeButtonProps = ComponentProps<'button'>;

// The button of an action that changes the team space: for a reader it stays shown, disabled, described by the reason.
// Foundry refuses the change anyway: the button only says it first.
export const ChangeButton = ({ type = 'button', disabled, 'aria-describedby': describedBy, ...button }: ChangeButtonProps) => {
  const reason = useContext(ReadOnlyReason);
  return <button {...button} type={type} disabled={disabled || reason !== null} aria-describedby={reason ?? describedBy} />;
};

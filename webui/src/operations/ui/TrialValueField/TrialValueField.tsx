// A value of the request to change (P1.5), under its name: one line, or several for a whole body or a text with line breaks. What the contract expects in its
// place is read with the field; it does not make the value invalid, as the mock may be sent it.
import { useId } from 'react';
import type { TrialValue } from '../useTryOnMockViewModel/useTryOnMockViewModel';

export type TrialValueFieldProps = { value: TrialValue; onChange: (id: string, value: string) => void };

export const TrialValueField = ({ value: { id, name, value, several, departure }, onChange }: TrialValueFieldProps) => {
  const field = useId();
  const told = `${field}-told`;
  const shared = { id: field, value, 'aria-describedby': departure ? told : undefined, spellCheck: false, autoComplete: 'off' };
  return (
    <div className="trial-value">
      <label htmlFor={field}>{name}</label>
      {several
        ? <textarea {...shared} rows={8} onChange={event => onChange(id, event.target.value)} />
        : <input {...shared} type="text" onChange={event => onChange(id, event.target.value)} />}
      <p id={told} className="departure" aria-live="polite">{departure}</p>
    </div>
  );
};

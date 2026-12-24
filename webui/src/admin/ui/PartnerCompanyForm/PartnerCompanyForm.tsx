// The form that changes a partner company (FR-603), under the table. Escape gives it up. Every expression is a field of the
// ViewModel.
import { useEffect, useRef } from 'react';
import type { PartnerCompanyChangeViewModel } from '../usePartnerCompanyChange/usePartnerCompanyChange';
import './PartnerCompanyForm.css';

export type PartnerCompanyFormProps = { form: PartnerCompanyChangeViewModel };

export const PartnerCompanyForm = ({ form: vm }: PartnerCompanyFormProps) => {
  const form = useRef<HTMLFormElement>(null);
  const { cancel } = vm;
  useEffect(() => form.current?.querySelector('input')?.focus(), []);
  useEffect(() => {
    const givenUp = (event: KeyboardEvent) => {
      // The whole path of the key: the document sees the custom element alone, not the field inside it.
      if (event.key === 'Escape' && form.current && event.composedPath().includes(form.current)) {
        cancel();
      }
    };
    document.addEventListener('keydown', givenUp);
    return () => document.removeEventListener('keydown', givenUp);
  }, [cancel]);
  return (
    <form ref={form} className="partner-company-form" aria-labelledby="partner-company-form-title" noValidate onSubmit={vm.save}>
      <h4 id="partner-company-form-title">{vm.title}</h4>
      {vm.fields.map(field => (
        <div key={field.key} className="field">
          <label htmlFor={`partner-company-${field.key}`}>{field.label}</label>
          <input id={`partner-company-${field.key}`} type={field.type} value={field.value} onChange={event => field.write(event.target.value)}
            aria-describedby={field.hint ? `partner-company-${field.key}-hint` : undefined} required spellCheck={false} autoComplete="off" />
          {field.hint ? <p id={`partner-company-${field.key}-hint`} className="hint">{field.hint}</p> : null}
        </div>
      ))}
      <p className="actions">
        <button type="submit" className="primary small" disabled={!vm.savable} aria-disabled={vm.saving}>{vm.saveLabel}</button>
        <button type="button" className="secondary small" onClick={cancel}>{vm.cancelLabel}</button>
      </p>
      {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
    </form>
  );
};

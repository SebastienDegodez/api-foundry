// Declares an organisation of Azure DevOps (EP-007) by the name people know it by and its identifier: never an address.
import type { ForgeField, TrustedForgesViewModel } from '../../useTrustedForgesViewModel/useTrustedForgesViewModel';

export type DeclarationFormProps = Pick<TrustedForgesViewModel, 'label' | 'nodeOf' | 'form'>;

export const DeclarationForm = ({ label, nodeOf, form }: DeclarationFormProps) => {
  const field = (key: ForgeField, value: string, type: (value: string) => void) => {
    const refused = form.refused === key;
    return (
      <div className="field">
        <label htmlFor={`forge-${key}`}>{label(`ui.admin.forges.field.${key}`)}</label>
        <input id={`forge-${key}`} type="text" ref={nodeOf(key)} value={value} onChange={event => type(event.target.value)} readOnly={form.declaring} spellCheck={false} autoComplete="off"
          aria-describedby={refused ? `forge-${key}-hint forge-refusal` : `forge-${key}-hint`} aria-invalid={refused ? true : undefined} />
        <p id={`forge-${key}-hint`} className="hint">{label(`ui.admin.forges.field.${key}.hint`)}</p>
      </div>
    );
  };
  return (
    <form aria-labelledby="forge-declaration-title" noValidate onSubmit={form.declare}>
      <h4 id="forge-declaration-title">{label('ui.admin.forges.form.title')}</h4>
      {field('name', form.name, form.typeName)}
      {field('identifier', form.identifier, form.typeIdentifier)}
      {form.refusal ? <p id="forge-refusal" className="refusal" role="alert">{form.refusal}</p> : null}
      <button type="submit" className="primary small" ref={nodeOf('declare')} disabled={!form.ready} aria-disabled={form.declaring}>{label('ui.admin.forges.declare')}</button>
    </form>
  );
};

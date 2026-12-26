// Authorises the pipeline of a repository of GitHub to read the contract of an API (EP-007): the API is chosen in the Administration alone.
import type { TrustedPipelinesViewModel } from '../../useTrustedPipelines/useTrustedPipelines';
import type { TrustedPipelinesProps } from '../TrustedPipelines';

export type AuthorisationFormProps = Pick<TrustedPipelinesViewModel, 'label' | 'nodeOf'> & Pick<TrustedPipelinesProps, 'of' | 'apis'> & { form: NonNullable<TrustedPipelinesViewModel['form']> };

export const AuthorisationForm = ({ label, nodeOf, form, of, apis }: AuthorisationFormProps) => (
  <form aria-labelledby={`${of}-pipelines-add-title`} noValidate onSubmit={form.add}>
    <h4 id={`${of}-pipelines-add-title`}>{label('ui.pipelines.form.title')}</h4>
    {of === 'instance' ? (
      <div className="field">
        <label htmlFor="instance-pipelines-api">{label('ui.pipelines.field.api')}</label>
        <select id="instance-pipelines-api" className="foundry-select" value={form.api} disabled={form.adding} onChange={event => form.chooseApi(event.target.value)}>
          {apis.map(name => <option key={name} value={name}>{name}</option>)}
        </select>
      </div>
    ) : null}
    <div className="field">
      <label htmlFor={`${of}-pipelines-repository`}>{label('ui.pipelines.field.repository')}</label>
      <input id={`${of}-pipelines-repository`} type="text" ref={nodeOf('repository')} value={form.repository} onChange={event => form.typeRepository(event.target.value)}
        readOnly={form.adding} spellCheck={false} autoComplete="off" autoCapitalize="none" aria-invalid={form.refused ? true : undefined}
        aria-describedby={form.refused ? `${of}-pipelines-hint ${of}-pipelines-refusal` : `${of}-pipelines-hint`} />
      <p id={`${of}-pipelines-hint`} className="hint">{label('ui.pipelines.field.repository.hint')}</p>
    </div>
    {form.refusal ? <p id={`${of}-pipelines-refusal`} className="refusal" role="alert">{form.refusal}</p> : null}
    <button type="submit" className="primary small" ref={nodeOf('add')} disabled={!form.ready} aria-disabled={form.adding}>{label('ui.pipelines.add')}</button>
  </form>
);

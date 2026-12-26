// The pipelines trusted with the contract of an API (EP-007), those of one API or of the instance: each repository, who added it and whether
// it holds the SDK, the form that authorises one, then the journal. Without the right to manage them, neither the form nor « Révoquer ».
import { ConfirmationWindow } from '../ConfirmationWindow/ConfirmationWindow';
import type { TrustedPipelinesViewModel } from '../useTrustedPipelines/useTrustedPipelines';
import { AuthorisationForm } from './AuthorisationForm/AuthorisationForm';
import './TrustedPipelines.css';

export type TrustedPipelinesProps = {
  pipelines: TrustedPipelinesViewModel;
  // « api »: those of one API, on its page; « instance »: all of them, whose API is chosen in the form.
  of: 'api' | 'instance';
  apis: string[];
};

export const TrustedPipelines = ({ pipelines: { label, nodeOf, rows, form, journal, ...vm }, of, apis }: TrustedPipelinesProps) => (
  <section className="card trusted-pipelines" aria-labelledby={`${of}-pipelines-title`}>
    <h3 id={`${of}-pipelines-title`} tabIndex={-1} ref={nodeOf('title')}>{label('ui.pipelines.title')}</h3>
    <p className="hint">{label(`ui.pipelines.intro.${of}`)}</p>
    {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
    <output className="said">{vm.said}</output>
    {rows && rows.length > 0 ? (
      <ul className="trusted" aria-labelledby={`${of}-pipelines-title`}>
        {rows.map(({ id, text, suspended, revoke, revokeName }) => (
          <li key={id}>
            <span className="named">
              {text}
              {suspended ? <span className="suspended">{label('ui.pipelines.suspended')}</span> : null}
            </span>
            {revoke ? (
              <button type="button" className="secondary small" ref={nodeOf(`revoke ${id}`)} aria-label={revokeName} onClick={revoke}>
                {label('ui.pipelines.revoke')}
              </button>
            ) : null}
          </li>
        ))}
      </ul>
    ) : null}
    {rows?.length === 0 ? <p className="hint">{label('ui.pipelines.none')}</p> : null}
    {form ? <AuthorisationForm label={label} nodeOf={nodeOf} form={form} of={of} apis={apis} /> : null}
    {journal.length > 0 ? (
      <>
        <h4 id={`${of}-pipelines-journal`}>{label('ui.pipelines.journal')}</h4>
        <ul className="journal" aria-labelledby={`${of}-pipelines-journal`}>
          {journal.map(({ key, what, trace }) => <li key={key}>{what} <span className="trace">{trace}</span></li>)}
        </ul>
      </>
    ) : null}
    {vm.confirmation ? <ConfirmationWindow confirmation={vm.confirmation} /> : null}
  </section>
);

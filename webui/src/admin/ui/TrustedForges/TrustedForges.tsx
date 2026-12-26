// The trusted forges in the Administration (EP-007): the organisations of Azure DevOps declared, each with the address of its issuer
// and who declared it, the form that declares one, then the journal. The zone says what declaring opens: the contract of its API, to the
// pipeline of an SDK repository, and nothing else.
import { ConfirmationWindow } from '../../../shared/ConfirmationWindow/ConfirmationWindow';
import type { TrustedForgesViewModel } from '../useTrustedForgesViewModel/useTrustedForgesViewModel';
import { DeclarationForm } from './DeclarationForm/DeclarationForm';
import './TrustedForges.css';

export type TrustedForgesProps = { forges: TrustedForgesViewModel };

export const TrustedForges = ({ forges: { label, nodeOf, rows, form, journal, ...vm } }: TrustedForgesProps) => (
  <section className="card trusted-forges" aria-labelledby="trusted-forges-title">
    <h3 id="trusted-forges-title" tabIndex={-1} ref={nodeOf('title')}>{label('ui.admin.forges.title')}</h3>
    <p className="hint">{label('ui.admin.forges.intro')}</p>
    <p className="opens">{label('ui.admin.forges.opens')}</p>
    {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
    <output className="said">{vm.said}</output>
    {rows ? (
      <>
        <h4 id="trusted-forges-declared">{label('ui.admin.forges.declared')}</h4>
        {rows.length > 0 ? (
          <ul className="declared" aria-labelledby="trusted-forges-declared">
            {rows.map(({ id, text, withdraw }) => (
              <li key={id}>
                <span id={`forge-${id}`} className="named">{text}</span>
                <button type="button" className="secondary small" ref={nodeOf(`withdraw ${id}`)} aria-describedby={`forge-${id}`} onClick={withdraw}>
                  {label('ui.admin.forges.withdraw')}
                </button>
              </li>
            ))}
          </ul>
        ) : <p className="hint">{label('ui.admin.forges.none')}</p>}
        <DeclarationForm label={label} nodeOf={nodeOf} form={form} />
      </>
    ) : null}
    {journal.length > 0 ? (
      <>
        <h4 id="trusted-forges-journal">{label('ui.admin.forges.journal')}</h4>
        <ul className="journal" aria-labelledby="trusted-forges-journal">
          {journal.map(({ key, what, trace }) => <li key={key}>{what} <span className="trace">{trace}</span></li>)}
        </ul>
      </>
    ) : null}
    {vm.confirmation ? <ConfirmationWindow confirmation={vm.confirmation} /> : null}
  </section>
);

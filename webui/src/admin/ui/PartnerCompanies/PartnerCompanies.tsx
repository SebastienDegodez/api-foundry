// The partner companies in the Administration (FR-603): each one with its issuer, its administrator and who declared it and
// changed it when, « Modifier », « Exporter » and « Retirer » for those declared here, the
// declaration of a new one, the import of one exported, then the journal. Every expression is a field of the ViewModel.
import type { PartnerCompaniesViewModel } from '../usePartnerCompaniesViewModel/usePartnerCompaniesViewModel';
import { PartnerCompanyForm } from '../PartnerCompanyForm/PartnerCompanyForm';
import { PartnerCompanyImport } from '../PartnerCompanyImport/PartnerCompanyImport';
import { ConfirmationWindow } from '../../../shared/ConfirmationWindow/ConfirmationWindow';
import './PartnerCompanies.css';

export type PartnerCompaniesProps = { partners: PartnerCompaniesViewModel };

export const PartnerCompanies = ({ partners: vm }: PartnerCompaniesProps) => (
  <section className="card partner-companies" aria-labelledby="partner-companies-title">
    <h3 id="partner-companies-title" tabIndex={-1} ref={vm.nodeOf('title')}>{vm.label('ui.admin.partners.title')}</h3>
    <p className="hint">{vm.label('ui.admin.partners.intro')}</p>
    {vm.empty ? (
      <p className="empty">{vm.empty}</p>
    ) : (
      <table aria-labelledby="partner-companies-title">
        <thead>
          <tr>
            <th scope="col">{vm.label('ui.admin.partners.company')}</th>
            <th scope="col">{vm.label('ui.admin.partners.issuer')}</th>
            <th scope="col">{vm.label('ui.admin.partners.administrator')}</th>
            <th scope="col">{vm.label('ui.admin.partners.portal')}</th>
            <th scope="col">{vm.label('ui.admin.partners.declaration')}</th>
            <th scope="col">{vm.label('ui.admin.partners.actions')}</th>
          </tr>
        </thead>
        <tbody>
          {vm.rows.map(row => (
            <tr key={row.key}>
              <th scope="row" id={`partner-company-${row.key}`}>{row.name}</th>
              <td><code>{row.issuer}</code></td>
              <td>{row.administrator}</td>
              <td><code>{row.portal}</code></td>
              <td>
                {row.declaration}
                {row.change ? <span className="change">{row.change}</span> : null}
              </td>
              <td className="actions">
                {row.decidable ? (
                  <>
                    <button type="button" className="secondary small" aria-describedby={`partner-company-${row.key}`} ref={vm.nodeOf(`change:${row.key}`)}
                      onClick={() => vm.change(row.key)}>{vm.label('ui.admin.partners.change')}</button>
                    <button type="button" className="secondary small" aria-describedby={`partner-company-${row.key}`}
                      onClick={() => vm.exportOf(row.key)}>{vm.label('ui.admin.partners.export')}</button>
                    <button type="button" className="secondary small" aria-describedby={`partner-company-${row.key}`} ref={vm.nodeOf(`withdraw:${row.key}`)}
                      onClick={() => vm.withdraw(row.key)}>{vm.label('ui.admin.partners.withdraw')}</button>
                  </>
                ) : null}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    )}
    <output className="exported">{vm.exported}</output>
    {vm.unread ? <p className="refusal" role="alert">{vm.unread}</p> : null}
    {vm.form ? <PartnerCompanyForm key={vm.form.title} form={vm.form} /> : null}
    {vm.confirmation ? <ConfirmationWindow confirmation={vm.confirmation} /> : null}
    <form className="declaration" onSubmit={vm.declare} noValidate>
      {vm.fields.map(field => (
        <label key={field.key}>
          {field.label}
          <input type={field.type} value={field.value} onChange={event => field.write(event.target.value)}
            placeholder={field.example} required spellCheck={false} autoComplete="off" />
        </label>
      ))}
      <button type="submit" className="primary small" disabled={!vm.declarable}>{vm.label('ui.admin.partners.declare')}</button>
    </form>
    {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
    <PartnerCompanyImport importing={vm.importing} />
    {vm.journal.length > 0 ? (
      <>
        <h4 id="partner-companies-journal">{vm.label('ui.admin.partners.journal')}</h4>
        <ul className="journal" aria-labelledby="partner-companies-journal">
          {vm.journal.map(line => <li key={line.key}>{line.text}</li>)}
        </ul>
      </>
    ) : null}
  </section>
);

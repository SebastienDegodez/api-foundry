// The partner companies in the Administration (FR-603): each one with its issuer, its administrator and who declared it when,
// then the declaration of a new one. Every expression is a field of the ViewModel.
import type { PartnerCompaniesViewModel } from '../usePartnerCompaniesViewModel/usePartnerCompaniesViewModel';
import './PartnerCompanies.css';

export type PartnerCompaniesProps = { partners: PartnerCompaniesViewModel };

export const PartnerCompanies = ({ partners: vm }: PartnerCompaniesProps) => (
  <section className="card partner-companies" aria-labelledby="partner-companies-title">
    <h3 id="partner-companies-title">{vm.label('ui.admin.partners.title')}</h3>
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
          </tr>
        </thead>
        <tbody>
          {vm.rows.map(row => (
            <tr key={row.key}>
              <th scope="row">{row.name}</th>
              <td><code>{row.issuer}</code></td>
              <td>{row.administrator}</td>
              <td><code>{row.portal}</code></td>
              <td>{row.declaration}</td>
            </tr>
          ))}
        </tbody>
      </table>
    )}
    <form onSubmit={vm.declare} noValidate>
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
  </section>
);

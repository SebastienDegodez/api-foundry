import type { AdminViewModel } from '../useAdminViewModel';

export type DataRulesProps = Pick<AdminViewModel, 'label'>;

// Zone 3: the data rules Foundry applies to every AI call, shown and never changed here.
export const DataRules = ({ label }: DataRulesProps) => (
  <section className="card rules" aria-labelledby="rules-heading">
    <h3 id="rules-heading">{label('ui.admin.rules')}</h3>
    <label className="rule"><input type="checkbox" checked disabled readOnly /> {label('ui.admin.rules.synthetic')}</label>
    {' '}<label className="rule"><input type="checkbox" checked disabled readOnly /> {label('ui.admin.rules.journal')}</label>
    {' '}<label className="rule"><input type="checkbox" disabled /> {label('ui.admin.rules.network')}</label>
    <p className="hint">{label('ui.admin.rules.hint')}</p>
  </section>
);

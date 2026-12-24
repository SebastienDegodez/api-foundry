// The « Droits » screen of the Administration (A2.2): the team space, who has a role there and the form that gives one, the rights on
// one API and why each has theirs, then
// what each role allows beside the journal of the decisions. Every expression is a field of the ViewModel.
import { ApiRightsCard } from '../ApiRightsCard/ApiRightsCard';
import { RoleForm } from '../RoleForm/RoleForm';
import { RoleHolders } from '../RoleHolders/RoleHolders';
import { RoleJournal } from '../RoleJournal/RoleJournal';
import { RolePermissions } from '../RolePermissions/RolePermissions';
import type { RightsViewModel } from '../useRightsViewModel/useRightsViewModel';
import './RightsView.css';

export type RightsViewProps = { viewModel: RightsViewModel };

export const RightsView = ({ viewModel: vm }: RightsViewProps) => {
  const { label, spaces } = vm;
  return (
    <section id="rights" aria-labelledby="rights-heading">
      <p className="crumbs">{label('ui.rights.crumbs')}</p>
      <div className="zone-header">
        <div>
          <h2 id="rights-heading">{label('ui.rights.title')}</h2>
          <p>{label('ui.rights.intro')}</p>
        </div>
        {spaces ? (
          <label>
            {label('ui.rights.space')}
            <select className="foundry-select" value={spaces.chosen} onChange={event => spaces.choose(event.target.value)}>
              {spaces.all.map(space => <option key={space}>{space}</option>)}
            </select>
          </label>
        ) : null}
      </div>
      {vm.noSpace ? <p className="empty">{label('ui.rights.noSpace')}</p> : null}
      {vm.holders ? (
        <section className="card" aria-labelledby="rights-holders-title">
          <h3 id="rights-holders-title">{label('ui.rights.holders.title')}</h3>
          <p className="hint">{label('ui.rights.holders.intro')}</p>
          <RoleHolders label={label} holders={vm.holders} roles={vm.roles} />
          <RoleForm label={label} form={vm.form} roles={vm.roles} />
        </section>
      ) : null}
      {vm.onApi ? <ApiRightsCard label={label} card={vm.onApi} /> : null}
      <div className="columns">
        <RolePermissions label={label} roles={vm.roles} permissions={vm.permissions} />
        {vm.journal ? <RoleJournal label={label} journal={vm.journal} /> : null}
      </div>
    </section>
  );
};

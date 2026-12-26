// The « Droits » screen of the Administration (A2.2): the requests to join that wait for an answer (A2.11), the team space, who has a role
// there and the form that gives one, the rights on one API and why each has theirs, the personal tokens created for the space (A6.4), then
// what each role allows beside the journal of the decisions. Who only reads the rights sees them all, with the
// reason why nothing can be changed. Every expression is a field of the ViewModel.
import { ReadOnlyReason } from '../../../shared/ChangeButton/ChangeButton';
import { IssuedTokens } from '../../../shared/IssuedTokens/IssuedTokens';
import { ApiRightsCard } from '../ApiRightsCard/ApiRightsCard';
import { JoinRequestsCard } from '../JoinRequestsCard/JoinRequestsCard';
import { RoleForm } from '../RoleForm/RoleForm';
import { RoleHolders } from '../RoleHolders/RoleHolders';
import { RoleJournal } from '../RoleJournal/RoleJournal';
import { RolePermissions } from '../RolePermissions/RolePermissions';
import type { RightsViewModel } from '../useRightsViewModel/useRightsViewModel';
import './RightsView.css';

const READ_ONLY = 'rights-read-only';

export type RightsViewProps = { viewModel: RightsViewModel };

export const RightsView = ({ viewModel: vm }: RightsViewProps) => {
  const { label, spaces } = vm;
  return (
    <ReadOnlyReason value={vm.readOnly ? READ_ONLY : null}>
      <section id="rights" aria-labelledby="rights-heading">
        <p className="crumbs">
          {label('ui.rights.crumbs')}
          {vm.back ? <>{' · '}<a href="#admin" onClick={vm.back}>{label('ui.rights.back')}</a></> : null}
        </p>
        <div className="zone-header">
          <div>
            <h2 id="rights-heading">{label('ui.rights.title')}</h2>
            <p>{label('ui.rights.intro')}</p>
          </div>
          {spaces ? (
            <label>
              {label('ui.rights.space')}
              <select className="foundry-select" value={spaces.chosen} onChange={event => spaces.choose(event.target.value)}>
                {spaces.all.map(({ id, text }) => <option key={id} value={id}>{text}</option>)}
              </select>
            </label>
          ) : null}
        </div>
        {vm.requests ? <JoinRequestsCard label={label} card={vm.requests} roles={vm.roles} /> : null}
        {vm.noSpace ? <p className="empty">{label('ui.rights.noSpace')}</p> : null}
        {vm.readOnly ? <p id={READ_ONLY} className="read-only">{vm.readOnly}</p> : null}
        {vm.holders ? (
          <section className="card" aria-labelledby="rights-holders-title">
            <h3 id="rights-holders-title">{label('ui.rights.holders.title')}</h3>
            <p className="hint">{label('ui.rights.holders.intro')}</p>
            <RoleHolders label={label} holders={vm.holders} roles={vm.roles} />
            {vm.form ? <RoleForm label={label} form={vm.form} roles={vm.roles} /> : null}
          </section>
        ) : null}
        {vm.onApi ? <ApiRightsCard label={label} card={vm.onApi} /> : null}
        {vm.tokens ? <IssuedTokens label={label} tokens={vm.tokens} of="space" /> : null}
        <div className="columns">
          <RolePermissions label={label} roles={vm.roles} permissions={vm.permissions} />
          {vm.journal ? <RoleJournal label={label} journal={vm.journal} /> : null}
        </div>
      </section>
    </ReadOnlyReason>
  );
};

// The identity provider in the Administration (A1.7): which one signs people in, then what it sent of the person who reads, so that they
// know how the groups to give a role to are written. Nothing here changes it.
import type { IdentityProviderViewModel } from '../useIdentityProviderViewModel/useIdentityProviderViewModel';
import { Facts } from './Facts/Facts';
import './IdentityProvider.css';

export type IdentityProviderProps = { identity: IdentityProviderViewModel };

export const IdentityProvider = ({ identity: { label, managed, refusal, read } }: IdentityProviderProps) => (
  <section className="card identity-provider" aria-labelledby="identity-provider-title">
    <h3 id="identity-provider-title">{label('ui.admin.identity.title')}</h3>
    <p className="hint">{label('ui.admin.identity.intro')}</p>
    {managed ? <p className="managed">{managed}</p> : null}
    {refusal ? <p className="refusal" role="alert">{refusal}</p> : null}
    {read ? (
      <>
        <Facts facts={read.provider} />
        <h4>{label('ui.admin.identity.sent')}</h4>
        <p className="hint">{label('ui.admin.identity.sent.hint')}</p>
        <Facts facts={read.person} />
        <h5 id="identity-provider-groups">{label('ui.admin.identity.groups')}</h5>
        {read.noGroup ? <p>{read.noGroup}</p> : (
          <ul aria-labelledby="identity-provider-groups">
            {read.groups.map(group => <li key={group}>{group}</li>)}
          </ul>
        )}
      </>
    ) : null}
  </section>
);

// The Administration screen of the AI providers (PRD §19, Administration : fournisseurs IA; E4.5, §11 Audit): its header
// (zone 1), the providers the instance enables (zone 2), the data rules (zone 3), the calls of the last thirty days
// (zone 4) and the latest calls; then the SDK repositories given to Foundry and the setting « Dépôt SDK .NET » of an API
// (EP-007), offered to an administrator only, and the zones that have a ViewModel of their own (the team spaces, A2.2, the personal tokens, A6.4, and the partner companies, FR-603). Every expression is a row of the ViewModel.
import type { ReactNode } from 'react';
import { AiCalls } from './AiCalls/AiCalls';
import { AiUsage } from './AiUsage/AiUsage';
import { Crumbs } from './Crumbs/Crumbs';
import { DataRules } from './DataRules/DataRules';
import { ProvidersTable } from './ProvidersTable/ProvidersTable';
import { SdkRepositories } from './SdkRepositories/SdkRepositories';
import type { AdminViewModel } from './useAdminViewModel';

export type AdminViewProps = { viewModel: AdminViewModel; children?: ReactNode };

export const AdminView = ({ viewModel: vm, children }: AdminViewProps) => {
  const { label } = vm;
  return (
    <section id="administration" className="administration">
      <Crumbs label={label} back={vm.back} />
      <section className="zone-header" aria-labelledby="admin-heading">
        <h2 id="admin-heading">{label('ui.admin.title')}</h2>
        <p>{label('ui.admin.intro')}</p>
      </section>
      {vm.providers ? <ProvidersTable label={label} providers={vm.providers} /> : null}
      <div className="columns">
        <DataRules label={label} />
        <AiUsage label={label} usage={vm.usage} />
      </div>
      {vm.calls ? <AiCalls label={label} calls={vm.calls} /> : null}
      {vm.sdk ? <SdkRepositories label={label} sdk={vm.sdk} /> : null}
      {children}
    </section>
  );
};

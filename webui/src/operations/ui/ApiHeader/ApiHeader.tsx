// The header of the page of an API (EP-001-S24): the way back, then the name of the API with its protocol, its team and its version in
// chips. Who may see it is chosen beside them, never for an API no team owns (A4.2).
import type { ReactNode } from 'react';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { ApiCrumbs } from '../ApiCrumbs/ApiCrumbs';

export const ApiHeader = ({ vm, visibilityPanel }: { vm: OperationPageViewModel; visibilityPanel: ReactNode }) => (
  <header id="api-header" className="api-header">
    <ApiCrumbs vm={vm} />
    <div className="identity">
      <h2 id="operations-title">{vm.name}</h2>
      {vm.header ? (
        <>
          {vm.header.protocol ? <span className={`chip protocol ${vm.header.protocolKey}`}>{vm.header.protocol}</span> : null}
          <span className="chip owner">{vm.header.owner}</span>
          <span className="chip version">{vm.header.version}</span>
        </>
      ) : null}
      {vm.header && !vm.unowned ? visibilityPanel : null}
    </div>
  </header>
);

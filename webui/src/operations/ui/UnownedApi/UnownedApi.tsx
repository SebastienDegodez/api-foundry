import type { ReactNode } from 'react';
import './UnownedApi.css';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';

export type UnownedApiProps = Pick<OperationPageViewModel, 'label'> & { imported: string; claimPanel?: ReactNode };

// The page of an API no team owns, under its name, its protocol and its version (A4.2): that it has no owner, who gives it one, and
// when it was imported; under it, what app/ gives of its claim by the team space of the person (A4.4).
export const UnownedApi = ({ label, imported, claimPanel = null }: UnownedApiProps) => (
  <div className="unowned-api">
    <h3>{label('ui.operations.unowned')}</h3>
    <p>{label('ui.operations.unowned.hint')}</p>
    <p className="imported">{imported}</p>
    {claimPanel}
  </div>
);

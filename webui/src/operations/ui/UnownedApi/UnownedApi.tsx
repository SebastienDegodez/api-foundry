import './UnownedApi.css';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';

export type UnownedApiProps = Pick<OperationPageViewModel, 'label'> & { imported: string };

// The page of an API no team owns, under its name, its protocol and its version (A4.2): that it has no owner, who gives it one, and
// when it was imported.
export const UnownedApi = ({ label, imported }: UnownedApiProps) => (
  <div className="unowned-api">
    <h3>{label('ui.operations.unowned')}</h3>
    <p>{label('ui.operations.unowned.hint')}</p>
    <p className="imported">{imported}</p>
  </div>
);

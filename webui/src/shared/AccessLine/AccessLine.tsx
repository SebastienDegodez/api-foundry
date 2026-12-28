import type { Label } from '../kernel/labels';
import './AccessLine.css';

export type AccessLineProps = { label: Label; access: string };

// The authentication an operation asks for, on one line under what the contract says of it.
export const AccessLine = ({ label, access }: AccessLineProps) => (
  <dl className="access-line">
    <dt>{label('ui.operations.access')}</dt>
    <dd>{access}</dd>
  </dl>
);

import './FieldName.css';

// The name of a field as the contract writes it, then « Abandonné » when the contract deprecates it.
export const FieldName = ({ name, deprecated }: { name: string; deprecated: string | null }) => (
  <>
    <code className={deprecated ? 'deprecated-field' : undefined}>{name}</code>
    {deprecated ? <>{' '}<span className="deprecated-mark">{deprecated}</span></> : null}
  </>
);

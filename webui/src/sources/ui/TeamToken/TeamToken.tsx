import type { SourcesViewModel } from '../useSourcesViewModel';

export type TeamTokenProps = { label: SourcesViewModel['label']; token: string };

// The team token, masked; only an administrator rotates it.
export const TeamToken = ({ label, token }: TeamTokenProps) => (
  <>
    <h4>{label('ui.sources.token')}</h4>
    <p className="token">
      <code id="team-token">{token}</code>
      {' '}<button type="button" className="secondary small" disabled title={label('ui.sources.rotateByAdministrator')}>
        {label('ui.sources.rotate')}
      </button>
    </p>
  </>
);

import { useCallback, useState } from 'react';
import { IssuedTokens } from '../../shared/IssuedTokens/IssuedTokens';
import { labelOf } from '../../shared/kernel/labels';
import { TrustedPipelines } from '../../shared/TrustedPipelines/TrustedPipelines';
import { useIssuedTokens } from '../../shared/useIssuedTokens/useIssuedTokens';
import { useTrustedPipelines } from '../../shared/useTrustedPipelines/useTrustedPipelines';
import { AdminView } from './AdminView';
import { ApiAssignments } from './ApiAssignments/ApiAssignments';
import { ApiClaims } from './ApiClaims/ApiClaims';
import { PartnerCompanies } from './PartnerCompanies/PartnerCompanies';
import { SandboxRepository } from './SandboxRepository/SandboxRepository';
import { TeamSpaces } from './TeamSpaces/TeamSpaces';
import { TokenPolicy } from './TokenPolicy/TokenPolicy';
import { TrustedForges } from './TrustedForges/TrustedForges';
import { useAdminViewModel, type AdminViewModelInput } from './useAdminViewModel';
import { useApiAssignmentsViewModel } from './useApiAssignmentsViewModel/useApiAssignmentsViewModel';
import { useApiClaimsViewModel } from './useApiClaimsViewModel/useApiClaimsViewModel';
import { usePartnerCompaniesViewModel, type PartnerCompaniesViewModelInput } from './usePartnerCompaniesViewModel/usePartnerCompaniesViewModel';
import { useSandboxRepositoryViewModel } from './useSandboxRepositoryViewModel/useSandboxRepositoryViewModel';
import { useSpaceRepositoriesViewModel } from './useSpaceRepositoriesViewModel/useSpaceRepositoriesViewModel';
import { useTeamSpacesViewModel, type TeamSpacesViewModelInput } from './useTeamSpacesViewModel/useTeamSpacesViewModel';
import { useTokenPolicyViewModel } from './useTokenPolicyViewModel/useTokenPolicyViewModel';
import { useTrustedForgesViewModel } from './useTrustedForgesViewModel/useTrustedForgesViewModel';

export type AdminScreenProps = AdminViewModelInput & Pick<PartnerCompaniesViewModelInput, 'saveFile'> & Pick<TeamSpacesViewModelInput, 'onNamed' | 'onMembers'>;

// Joins the ViewModels to their Views; the only place that knows both.
export const AdminScreen = ({ saveFile, onNamed, onMembers, ...input }: AdminScreenProps) => {
  const partners = usePartnerCompaniesViewModel({ api: input.api, labels: input.labels, saveFile });
  const sandbox = useSandboxRepositoryViewModel({ api: input.api, labels: input.labels });
  const spaces = useTeamSpacesViewModel({ api: input.api, labels: input.labels, onNamed, onMembers, onRefusal: input.onRefusal });
  const known = spaces?.rows ?? null;
  // Who owns an API is told by both zones, and decides which pipelines still read it: what one changes, the others read again.
  const [owners, setOwners] = useState(0);
  const claims = useApiClaimsViewModel({
    api: input.api, labels: input.labels, spaces: known, onValidated: () => {
      setOwners(count => count + 1);
      assignments.reload();
    }
  });
  const assignments = useApiAssignmentsViewModel({
    api: input.api, labels: input.labels, spaces: known, onDecided: () => {
      setOwners(count => count + 1);
      claims.reload();
    }
  });
  const repositories = useSpaceRepositoriesViewModel({
    api: input.api, labels: input.labels, onChanged: () => {
      setOwners(count => count + 1);
      claims.reload();
      assignments.reload();
    }
  });
  const forges = useTrustedForgesViewModel({ api: input.api, labels: input.labels });
  const policy = useTokenPolicyViewModel({ api: input.api, labels: input.labels });
  const { api, labels } = input;
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  const readTokens = useCallback(() => api.instanceTokens(), [api]);
  const tokens = useIssuedTokens({ label, labels, read: readTokens, revoke: id => api.revokePersonalToken(id) });
  const admin = useAdminViewModel(input);
  const apis = admin.sdk?.apis ?? [];
  const readPipelines = useCallback(() => api.trustedPipelines(), [api]);
  const pipelines = useTrustedPipelines({
    label, labels, read: readPipelines, apis, changes: owners,
    authorise: (name, repository) => api.authorisePipeline(name, repository), revoke: (name, repository) => api.revokePipeline(name, repository)
  });
  return (
    <AdminView viewModel={admin}>
      {spaces ? <TeamSpaces spaces={spaces} repositories={repositories} /> : null}
      {claims.panel ? <ApiClaims panel={claims.panel} /> : null}
      {assignments.panel ? <ApiAssignments panel={assignments.panel} /> : null}
      {forges ? <TrustedForges forges={forges} /> : null}
      {pipelines ? <TrustedPipelines pipelines={pipelines} of="instance" apis={apis} /> : null}
      {tokens ? <IssuedTokens label={label} tokens={tokens} of="instance">{policy ? <TokenPolicy policy={policy} /> : null}</IssuedTokens> : null}
      {partners ? <PartnerCompanies partners={partners} /> : null}
      {sandbox ? <SandboxRepository sandbox={sandbox} /> : null}
    </AdminView>
  );
};

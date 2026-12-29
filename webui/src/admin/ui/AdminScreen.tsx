import { useCallback, useState } from 'react';
import { IssuedTokens } from '../../shared/IssuedTokens/IssuedTokens';
import { labelOf } from '../../shared/kernel/labels';
import { TrustedPipelines } from '../../shared/TrustedPipelines/TrustedPipelines';
import { useIssuedTokens } from '../../shared/useIssuedTokens/useIssuedTokens';
import { useTrustedPipelines } from '../../shared/useTrustedPipelines/useTrustedPipelines';
import { AdminView } from './AdminView';
import { ApiAssignments } from './ApiAssignments/ApiAssignments';
import { ApiClaims } from './ApiClaims/ApiClaims';
import { ApiDeletions } from './ApiDeletions/ApiDeletions';
import { IdentityProvider } from './IdentityProvider/IdentityProvider';
import { InstanceAgents } from './InstanceAgents/InstanceAgents';
import { OtherTeamValidation } from './OtherTeamValidation/OtherTeamValidation';
import { PartnerCompanies } from './PartnerCompanies/PartnerCompanies';
import { SandboxRepository } from './SandboxRepository/SandboxRepository';
import { TeamSpaces } from './TeamSpaces/TeamSpaces';
import { TokenPolicy } from './TokenPolicy/TokenPolicy';
import { TrustedForges } from './TrustedForges/TrustedForges';
import { useAdminViewModel, type AdminViewModelInput } from './useAdminViewModel';
import { useApiAssignmentsViewModel } from './useApiAssignmentsViewModel/useApiAssignmentsViewModel';
import { useApiClaimsViewModel } from './useApiClaimsViewModel/useApiClaimsViewModel';
import { useApiDeletionsViewModel } from './useApiDeletionsViewModel/useApiDeletionsViewModel';
import { useInstanceAgentsViewModel } from './useInstanceAgentsViewModel/useInstanceAgentsViewModel';
import { useIdentityProviderViewModel } from './useIdentityProviderViewModel/useIdentityProviderViewModel';
import { useOtherTeamValidationViewModel } from './useOtherTeamValidationViewModel/useOtherTeamValidationViewModel';
import { usePartnerCompaniesViewModel, type PartnerCompaniesViewModelInput } from './usePartnerCompaniesViewModel/usePartnerCompaniesViewModel';
import { useSandboxRepositoryViewModel } from './useSandboxRepositoryViewModel/useSandboxRepositoryViewModel';
import { useSpaceArchivesViewModel } from './useSpaceArchivesViewModel/useSpaceArchivesViewModel';
import { useSpaceRepositoriesViewModel } from './useSpaceRepositoriesViewModel/useSpaceRepositoriesViewModel';
import { useTeamSpacesViewModel, type TeamSpacesViewModelInput } from './useTeamSpacesViewModel/useTeamSpacesViewModel';
import { useTokenPolicyViewModel } from './useTokenPolicyViewModel/useTokenPolicyViewModel';
import { useTrustedForgesViewModel } from './useTrustedForgesViewModel/useTrustedForgesViewModel';

export type AdminScreenProps = AdminViewModelInput & Pick<PartnerCompaniesViewModelInput, 'saveFile'> & Pick<TeamSpacesViewModelInput, 'onNamed' | 'onMembers'> & {
  // Whether Foundry is shown inside Microcks, which then signs the person in.
  inMicrocks?: boolean;
};

// Joins the ViewModels to their Views; the only place that knows both.
export const AdminScreen = ({ saveFile, onNamed, onMembers, inMicrocks = false, ...input }: AdminScreenProps) => {
  const partners = usePartnerCompaniesViewModel({ api: input.api, labels: input.labels, saveFile });
  const sandbox = useSandboxRepositoryViewModel({ api: input.api, labels: input.labels });
  const spaces = useTeamSpacesViewModel({ api: input.api, labels: input.labels, onNamed, onMembers, onRefusal: input.onRefusal });
  const known = spaces?.rows ?? null;
  // Who owns an API, and which are deleted, is told by several zones, and decides which pipelines still read it: what one changes, the others read again.
  const [changes, setChanges] = useState(0);
  const tell = (...zones: { reload: () => void }[]) => {
    setChanges(count => count + 1);
    zones.forEach(zone => zone.reload());
  };
  const claims = useApiClaimsViewModel({ api: input.api, labels: input.labels, spaces: known, onValidated: () => tell(assignments, deletions) });
  const others = useOtherTeamValidationViewModel({ api: input.api, labels: input.labels, administers: known !== null });
  const assignments = useApiAssignmentsViewModel({ api: input.api, labels: input.labels, spaces: known, onDecided: () => tell(claims, deletions) });
  const deletions = useApiDeletionsViewModel({ api: input.api, labels: input.labels, spaces: known, onDecided: () => tell(claims, assignments) });
  const repositories = useSpaceRepositoriesViewModel({ api: input.api, labels: input.labels, onChanged: () => tell(claims, assignments, deletions) });
  const archives = useSpaceArchivesViewModel({
    api: input.api, labels: input.labels, spaces: known, onDecided: space => {
      onNamed();
      repositories.leave(space);
      tell(claims, assignments, deletions, ...(spaces ? [spaces] : []));
    }
  });
  const identity = useIdentityProviderViewModel({ api: input.api, labels: input.labels, inMicrocks });
  const forges = useTrustedForgesViewModel({ api: input.api, labels: input.labels });
  const policy = useTokenPolicyViewModel({ api: input.api, labels: input.labels });
  const { api, labels } = input;
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  const readTokens = useCallback(() => api.instanceTokens(), [api]);
  const tokens = useIssuedTokens({ label, labels, read: readTokens, revoke: id => api.revokePersonalToken(id) });
  const agents = useInstanceAgentsViewModel({ api, labels });
  const admin = useAdminViewModel({ ...input, changes });
  const apis = admin.sdk?.apis ?? [];
  const readPipelines = useCallback(() => api.trustedPipelines(), [api]);
  const pipelines = useTrustedPipelines({
    label, labels, read: readPipelines, apis, changes,
    authorise: (name, repository) => api.authorisePipeline(name, repository), revoke: (name, repository) => api.revokePipeline(name, repository)
  });
  return (
    <AdminView viewModel={admin}>
      {spaces ? <TeamSpaces spaces={spaces} repositories={repositories} archives={archives} /> : null}
      {identity ? <IdentityProvider identity={identity} /> : null}
      {claims.panel ? <ApiClaims panel={claims.panel}>{others ? <OtherTeamValidation others={others} /> : null}</ApiClaims> : null}
      {assignments.panel ? <ApiAssignments panel={assignments.panel} /> : null}
      {deletions.panel ? <ApiDeletions panel={deletions.panel} /> : null}
      {forges ? <TrustedForges forges={forges} /> : null}
      {pipelines ? <TrustedPipelines pipelines={pipelines} of="instance" apis={apis} /> : null}
      {tokens ? <IssuedTokens label={label} tokens={tokens} of="instance">{policy ? <TokenPolicy policy={policy} /> : null}</IssuedTokens> : null}
      {agents ? <InstanceAgents agents={agents} /> : null}
      {partners ? <PartnerCompanies partners={partners} /> : null}
      {sandbox ? <SandboxRepository sandbox={sandbox} /> : null}
    </AdminView>
  );
};

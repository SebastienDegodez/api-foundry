import { AdminView } from './AdminView';
import { ApiAssignments } from './ApiAssignments/ApiAssignments';
import { PartnerCompanies } from './PartnerCompanies/PartnerCompanies';
import { SandboxRepository } from './SandboxRepository/SandboxRepository';
import { TeamSpaces } from './TeamSpaces/TeamSpaces';
import { useAdminViewModel, type AdminViewModelInput } from './useAdminViewModel';
import { useApiAssignmentsViewModel } from './useApiAssignmentsViewModel/useApiAssignmentsViewModel';
import { usePartnerCompaniesViewModel, type PartnerCompaniesViewModelInput } from './usePartnerCompaniesViewModel/usePartnerCompaniesViewModel';
import { useSandboxRepositoryViewModel } from './useSandboxRepositoryViewModel/useSandboxRepositoryViewModel';
import { useSpaceRepositoriesViewModel } from './useSpaceRepositoriesViewModel/useSpaceRepositoriesViewModel';
import { useTeamSpacesViewModel, type TeamSpacesViewModelInput } from './useTeamSpacesViewModel/useTeamSpacesViewModel';

export type AdminScreenProps = AdminViewModelInput & Pick<PartnerCompaniesViewModelInput, 'saveFile'> & Pick<TeamSpacesViewModelInput, 'onNamed' | 'onMembers'>;

// Joins the ViewModels to their Views; the only place that knows both.
export const AdminScreen = ({ saveFile, onNamed, onMembers, ...input }: AdminScreenProps) => {
  const partners = usePartnerCompaniesViewModel({ api: input.api, labels: input.labels, saveFile });
  const sandbox = useSandboxRepositoryViewModel({ api: input.api, labels: input.labels });
  const spaces = useTeamSpacesViewModel({ api: input.api, labels: input.labels, onNamed, onMembers, onRefusal: input.onRefusal });
  const assignments = useApiAssignmentsViewModel({ api: input.api, labels: input.labels, spaces: spaces?.rows ?? null });
  const repositories = useSpaceRepositoriesViewModel({ api: input.api, labels: input.labels, onChanged: assignments.reload });
  return (
    <AdminView viewModel={useAdminViewModel(input)}>
      {spaces ? <TeamSpaces spaces={spaces} repositories={repositories} /> : null}
      {assignments.panel ? <ApiAssignments panel={assignments.panel} /> : null}
      {partners ? <PartnerCompanies partners={partners} /> : null}
      {sandbox ? <SandboxRepository sandbox={sandbox} /> : null}
    </AdminView>
  );
};

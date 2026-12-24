import { AdminView } from './AdminView';
import { PartnerCompanies } from './PartnerCompanies/PartnerCompanies';
import { useAdminViewModel, type AdminViewModelInput } from './useAdminViewModel';
import { usePartnerCompaniesViewModel, type PartnerCompaniesViewModelInput } from './usePartnerCompaniesViewModel/usePartnerCompaniesViewModel';

export type AdminScreenProps = AdminViewModelInput & Pick<PartnerCompaniesViewModelInput, 'saveFile'>;

// Joins the ViewModels to their Views; the only place that knows both.
export const AdminScreen = ({ saveFile, ...input }: AdminScreenProps) => {
  const partners = usePartnerCompaniesViewModel({ api: input.api, labels: input.labels, saveFile });
  return (
    <AdminView viewModel={useAdminViewModel(input)}>
      {partners ? <PartnerCompanies partners={partners} /> : null}
    </AdminView>
  );
};

import { AdminView } from './AdminView';
import { PartnerCompanies } from './PartnerCompanies/PartnerCompanies';
import { useAdminViewModel, type AdminViewModelInput } from './useAdminViewModel';
import { usePartnerCompaniesViewModel } from './usePartnerCompaniesViewModel/usePartnerCompaniesViewModel';

// Joins the ViewModels to their Views; the only place that knows both.
export const AdminScreen = (input: AdminViewModelInput) => {
  const partners = usePartnerCompaniesViewModel(input);
  return (
    <AdminView viewModel={useAdminViewModel(input)}>
      {partners ? <PartnerCompanies partners={partners} /> : null}
    </AdminView>
  );
};

import { PartnerPortalView } from '../PartnerPortalView/PartnerPortalView';
import { usePartnerPortalViewModel, type PartnerPortalViewModelInput } from '../usePartnerPortalViewModel/usePartnerPortalViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const PartnerCatalogueScreen = (input: PartnerPortalViewModelInput) => <PartnerPortalView viewModel={usePartnerPortalViewModel(input)} />;

import { PartnerPortalView } from '../PartnerPortalView/PartnerPortalView';
import { PartnerSearchView } from '../PartnerSearchView/PartnerSearchView';
import { usePartnerPortalViewModel, type PartnerPortalViewModelInput } from '../usePartnerPortalViewModel/usePartnerPortalViewModel';
import { usePartnerSearchViewModel, type PartnerSearchViewModelInput } from '../usePartnerSearchViewModel/usePartnerSearchViewModel';

export type PartnerCatalogueScreenProps = PartnerPortalViewModelInput & PartnerSearchViewModelInput;

// Joins the ViewModels to the Views, the search above the APIs open to the company; the only place that knows both.
export const PartnerCatalogueScreen = ({ api, catalogue, labels, onRefusal }: PartnerCatalogueScreenProps) => (
  <>
    <PartnerSearchView viewModel={usePartnerSearchViewModel({ api, labels, onRefusal })} />
    <PartnerPortalView viewModel={usePartnerPortalViewModel({ catalogue, labels })} />
  </>
);

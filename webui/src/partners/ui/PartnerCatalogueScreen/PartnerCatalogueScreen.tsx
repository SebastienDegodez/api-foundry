import type { PartnerPortalGateway } from '../../application/PartnersGateway';
import { PartnerPortalView } from '../PartnerPortalView/PartnerPortalView';
import { PartnerSearchView } from '../PartnerSearchView/PartnerSearchView';
import { usePartnerPortalViewModel, type PartnerPortalViewModelInput } from '../usePartnerPortalViewModel/usePartnerPortalViewModel';
import { usePartnerSearchViewModel } from '../usePartnerSearchViewModel/usePartnerSearchViewModel';

export type PartnerCatalogueScreenProps = PartnerPortalViewModelInput & { api: PartnerPortalGateway };

// Joins the ViewModels to the Views, the search above the APIs open to the company; the only place that knows both.
export const PartnerCatalogueScreen = ({ api, catalogue, labels }: PartnerCatalogueScreenProps) => (
  <>
    <PartnerSearchView viewModel={usePartnerSearchViewModel({ api, labels })} />
    <PartnerPortalView viewModel={usePartnerPortalViewModel({ catalogue, labels })} />
  </>
);

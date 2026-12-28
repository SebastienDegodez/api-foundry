import { CatalogueView, type CatalogueViewProps } from '../CatalogueView/CatalogueView';
import { useCatalogueViewModel, type CatalogueViewModelInput } from '../useCatalogueViewModel/useCatalogueViewModel';

export type CatalogueScreenProps = CatalogueViewModelInput & Pick<CatalogueViewProps, 'notice'>;

// Joins the ViewModel to the View; the only place that knows both.
export const CatalogueScreen = ({ notice, ...input }: CatalogueScreenProps) => <CatalogueView viewModel={useCatalogueViewModel(input)} notice={notice} />;

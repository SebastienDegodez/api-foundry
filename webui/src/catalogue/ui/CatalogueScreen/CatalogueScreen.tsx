import { CatalogueView, type CatalogueViewProps } from '../CatalogueView/CatalogueView';
import { useCatalogueViewModel, type CatalogueViewModelInput } from '../useCatalogueViewModel/useCatalogueViewModel';

export type CatalogueScreenProps = CatalogueViewModelInput & Pick<CatalogueViewProps, 'aside'>;

// Joins the ViewModel to the View; the only place that knows both.
export const CatalogueScreen = ({ aside, ...input }: CatalogueScreenProps) => <CatalogueView viewModel={useCatalogueViewModel(input)} aside={aside} />;

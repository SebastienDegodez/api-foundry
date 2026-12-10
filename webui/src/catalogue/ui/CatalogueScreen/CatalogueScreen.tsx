import { CatalogueView } from '../CatalogueView/CatalogueView';
import { useCatalogueViewModel, type CatalogueViewModelInput } from '../useCatalogueViewModel/useCatalogueViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const CatalogueScreen = (input: CatalogueViewModelInput) => <CatalogueView viewModel={useCatalogueViewModel(input)} />;

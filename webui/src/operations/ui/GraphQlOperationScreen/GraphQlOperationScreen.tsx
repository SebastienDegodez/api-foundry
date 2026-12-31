import { GraphQlOperationPanel } from '../GraphQlOperationPanel/GraphQlOperationPanel';
import { useGraphQlOperationViewModel, type GraphQlOperationViewModelInput } from '../useGraphQlOperationViewModel/useGraphQlOperationViewModel';

// Joins a query or a modification of a GraphQL API to its View.
export const GraphQlOperationScreen = (input: GraphQlOperationViewModelInput) => <GraphQlOperationPanel vm={useGraphQlOperationViewModel(input)} />;

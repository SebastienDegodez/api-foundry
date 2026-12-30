import { GraphQlOperationsPanel } from '../GraphQlOperationsPanel/GraphQlOperationsPanel';
import { useGraphQlOperationsViewModel, type GraphQlOperationsViewModelInput } from '../useGraphQlOperationsViewModel/useGraphQlOperationsViewModel';

// Joins the operations of a GraphQL API to their View.
export const GraphQlOperationsScreen = (input: GraphQlOperationsViewModelInput) => <GraphQlOperationsPanel vm={useGraphQlOperationsViewModel(input)} />;

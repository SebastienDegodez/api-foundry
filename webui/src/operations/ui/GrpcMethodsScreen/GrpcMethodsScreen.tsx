import { GrpcMethodsPanel } from '../GrpcMethodsPanel/GrpcMethodsPanel';
import { useGrpcMethodsViewModel, type GrpcMethodsViewModelInput } from '../useGrpcMethodsViewModel/useGrpcMethodsViewModel';

// Joins the methods of a gRPC service to their View.
export const GrpcMethodsScreen = (input: GrpcMethodsViewModelInput) => <GrpcMethodsPanel vm={useGrpcMethodsViewModel(input)} />;

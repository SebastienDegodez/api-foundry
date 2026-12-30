import { GrpcMethodPanel } from '../GrpcMethodPanel/GrpcMethodPanel';
import { useGrpcMethodViewModel, type GrpcMethodViewModelInput } from '../useGrpcMethodViewModel/useGrpcMethodViewModel';

// Joins a method of a gRPC service to its View.
export const GrpcMethodScreen = (input: GrpcMethodViewModelInput) => <GrpcMethodPanel vm={useGrpcMethodViewModel(input)} />;

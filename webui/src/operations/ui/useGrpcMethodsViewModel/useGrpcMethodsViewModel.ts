// The ViewModel of the methods of a gRPC service (FR-101) as Foundry read them. An answer that
// arrives once another API or gateway is asked, or after the end of the screen, is dropped; a refusal is shown by the shell.
import { useEffect, useEffectEvent, useMemo, useState } from 'react';
import type { GrpcMethods } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { grpcMethodsView, type GrpcMethodsView } from '../../application/grpc';
import type { OperationsGateway } from '../../application/OperationsGateway';

export type GrpcMethodsViewModelInput = {
  api: Pick<OperationsGateway, 'grpcMethods'>;
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Opens one of them.
  onChoose: (method: string) => void;
};

export type GrpcMethodsViewModel = {
  label: Label;
  // None until Foundry answered.
  methods: GrpcMethodsView | null;
  choose: (method: string) => void;
};

export function useGrpcMethodsViewModel({ api, name, labels, onRefusal, onChoose }: GrpcMethodsViewModelInput): GrpcMethodsViewModel {
  const label = useMemo<Label>(() => (key, ...parameters) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal) => onRefusal(refusal));
  const [page, setPage] = useState<GrpcMethods | null>(null);

  useEffect(() => {
    let asked = true;
    setPage(null);
    api.grpcMethods(name).then(answer => asked && setPage(answer), error => asked && reportRefusal(refusalOf(error)));
    return () => {
      asked = false;
    };
  }, [api, name]);

  const methods = useMemo(() => page && grpcMethodsView(label, page), [label, page]);
  return { label, methods, choose: onChoose };
}

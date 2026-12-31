// The ViewModel of the operations of a GraphQL API (FR-101): its queries and its modifications as Foundry read them. An answer that
// arrives once another API or gateway is asked, or after the end of the screen, is dropped; a refusal is shown by the shell.
import { useEffect, useEffectEvent, useMemo, useState } from 'react';
import type { GraphQlOperations } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { graphQlOperationsView, type OperationsView } from '../../application/graphQl';
import type { OperationsGateway } from '../../application/OperationsGateway';

export type GraphQlOperationsViewModelInput = {
  api: Pick<OperationsGateway, 'graphQlOperations'>;
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Opens one of them.
  onChoose: (operation: string) => void;
};

export type GraphQlOperationsViewModel = {
  label: Label;
  // None until Foundry answered.
  operations: OperationsView | null;
  choose: (operation: string) => void;
};

export function useGraphQlOperationsViewModel({ api, name, labels, onRefusal, onChoose }: GraphQlOperationsViewModelInput): GraphQlOperationsViewModel {
  const label = useMemo<Label>(() => (key, ...parameters) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal) => onRefusal(refusal));
  const [page, setPage] = useState<GraphQlOperations | null>(null);

  useEffect(() => {
    let asked = true;
    setPage(null);
    api.graphQlOperations(name).then(answer => asked && setPage(answer), error => asked && reportRefusal(refusalOf(error)));
    return () => {
      asked = false;
    };
  }, [api, name]);

  const operations = useMemo(() => page && graphQlOperationsView(label, page), [label, page]);
  return { label, operations, choose: onChoose };
}

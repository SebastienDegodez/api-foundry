import { useCallback, useMemo } from 'react';
import { labelOf, type Labels } from '../../../shared/kernel/labels';
import { TrustedPipelines } from '../../../shared/TrustedPipelines/TrustedPipelines';
import { useTrustedPipelines } from '../../../shared/useTrustedPipelines/useTrustedPipelines';
import type { PipelinesGateway } from '../../application/PipelinesGateway';

export type ApiPipelinesScreenProps = { api: PipelinesGateway; name: string; labels: Labels };

// The trusted pipelines of one API, on its page: joins the ViewModel to the View.
export const ApiPipelinesScreen = ({ api, name, labels }: ApiPipelinesScreenProps) => {
  const apis = useMemo(() => [name], [name]);
  const read = useCallback(() => api.apiPipelines(name), [api, name]);
  const pipelines = useTrustedPipelines({
    label: (key, ...parameters) => labelOf(labels, key, ...parameters), labels, read, apis,
    authorise: (of, repository) => api.authorisePipeline(of, repository), revoke: (of, repository) => api.revokePipeline(of, repository)
  });
  return pipelines ? <TrustedPipelines pipelines={pipelines} of="api" apis={apis} /> : null;
};

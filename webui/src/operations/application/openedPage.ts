// The page the ViewModel opens: that of an API, or that of one of its operations (FR-103). An operation the version in
// force does not hold is told beside the page, never to the shell: an API only proposed, which has a page and no operation in
// force yet, is told the same way, with its page. Any operation of an API no team owns opens the page of the API, which says so (A4.2).
import type { ApiPage } from '../../shared/kernel/foundry';
import { refusalOf, type Refusal } from '../../shared/kernel/labels';
import type { OperationsGateway } from './OperationsGateway';

export type OpenedPage = { page: ApiPage | null; notFound: Refusal | null };

const NOT_FOUND = 'OperationNotFound';

export async function openedPage(api: OperationsGateway, name: string, operation: string | null): Promise<OpenedPage> {
  if (operation === null) {
    return { page: await api.apiPage(name), notFound: null };
  }
  try {
    return { page: await api.operationPage(name, operation), notFound: null };
  } catch (error) {
    const refusal = refusalOf(error);
    if (refusal.reason === NOT_FOUND) {
      return { page: null, notFound: refusal };
    }
    if (refusal.reason === 'ApiWithoutOwner') {
      return { page: await api.apiPage(name), notFound: null };
    }
    if (refusal.reason === 'ApiNotInCatalogue') {
      return { page: await api.apiPage(name), notFound: { ...refusal, reason: NOT_FOUND, parameters: [name, operation] } };
    }
    throw error;
  }
}

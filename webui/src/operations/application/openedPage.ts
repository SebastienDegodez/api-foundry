// The page the ViewModel opens: that of an API, or that of one of its operations (FR-103). An operation the version in
// force does not hold is told beside the page, never to the shell: an API only proposed, which has a page and no operation in
// force yet, is told the same way, with its page. An operation of an Events API is read in the page of its API, which says all
// Foundry knows of it: its name holds a slash, which many proxies refuse in an address. Any operation of an API no team owns opens the page of the API, which says so (A4.2).
import type { ApiPage } from '../../shared/kernel/foundry';
import { refusalOf, type Refusal } from '../../shared/kernel/labels';
import { verbAndPath } from './operations';
import type { OperationsGateway } from './OperationsGateway';

export type OpenedPage = { page: ApiPage | null; notFound: Refusal | null };

const NOT_FOUND = 'OperationNotFound';

const unknown = (name: string, operation: string): Refusal => ({ message: '', reason: NOT_FOUND, parameters: [name, operation] });

function eventPage(page: ApiPage, operation: string): OpenedPage {
  const served = page.operations.find(one => one.operation === operation);
  if (served) {
    return { page: { ...page, operation: { ...served, fields: [] } }, notFound: null };
  }
  return { page, notFound: page.owner.kind === 'common' ? null : unknown(page.name, operation) };
}

export async function openedPage(api: OperationsGateway, name: string, operation: string | null): Promise<OpenedPage> {
  if (operation === null) {
    return { page: await api.apiPage(name), notFound: null };
  }
  if (verbAndPath(operation).event) {
    const page = await api.apiPage(name);
    if (page.protocol === 'EVENT') {
      return eventPage(page, operation);
    }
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
      return { page: await api.apiPage(name), notFound: { ...unknown(name, operation), message: refusal.message } };
    }
    throw error;
  }
}

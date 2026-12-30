import { describe, expect, it, vi } from 'vitest';
import type { ApiPage } from '../../shared/kernel/foundry';
import { anApiPage, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { openedPage } from './openedPage';

const created = { operation: 'SUBSCRIBE orders/created', key: 'SUBSCRIBE orders/created', group: null };
const events = anApiPage({ name: 'orders-events', protocol: 'EVENT', operations: [created], operation: null });
const apiOf = (page: ApiPage) => {
  const operationPage = vi.fn(async () => anApiPage({ name: 'asked' }));
  return { api: fakeFoundryApi({ apiPage: async () => page, operationPage }), operationPage };
};

// The name of a channel holds a slash, which many proxies refuse in an address: its operation is read in the page of its API.
describe('openedPage', () => {
  it('opens an operation of an Events API without asking its page by its name', async () => {
    const { api, operationPage } = apiOf(events);
    expect(await openedPage(api, 'orders-events', created.operation)).toEqual({ page: { ...events, operation: { ...created, fields: [] } }, notFound: null });
    expect(operationPage).not.toHaveBeenCalled();
  });

  it('says that an Events API does not hold the operation, beside its page', async () => {
    const { api } = apiOf(events);
    expect(await openedPage(api, 'orders-events', 'SUBSCRIBE orders/gone')).toEqual({
      page: events, notFound: { message: '', reason: 'OperationNotFound', parameters: ['orders-events', 'SUBSCRIBE orders/gone'] }
    });
  });

  it('opens the page of an Events API no team owns, which says so', async () => {
    const unowned = { ...events, owner: { kind: 'common' as const, teams: [] }, operations: [] };
    expect(await openedPage(apiOf(unowned).api, 'orders-events', created.operation)).toEqual({ page: unowned, notFound: null });
  });

  it('asks the page of an operation of a REST API, even one named as an event', async () => {
    const { api, operationPage } = apiOf({ ...events, protocol: 'REST' });
    expect((await openedPage(api, 'orders', 'SEND order')).page?.name).toBe('asked');
    expect(operationPage).toHaveBeenCalledWith('orders', 'SEND order');
  });
});

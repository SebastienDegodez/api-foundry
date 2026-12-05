import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { aProposal, anItem } from '../testing/fakeFoundryApi';
import { App } from './App';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.screens': 'Screens', 'ui.tab.overview': 'Overview', 'ui.tab.generate': 'Generate', 'ui.nav.build': 'Build',
  'ui.generate.heading': 'Generate examples', 'ui.generate': 'Generate', 'ui.microcks.choose': 'Choose an API',
  'ui.overview.waiting': 'Waiting for your decision', 'ui.refusal.NotYours': 'Not yours: {0}',
  'ui.tab.review': 'Review', 'ui.review.heading': 'Review of the examples'
};
const order = { name: 'Order API', version: '1.3', owners: ['payments-team'], common: false, mine: true, changeable: true, labels: [] };
let asked: { url: string; method: string }[] = [];
let generation: () => { status: number; body: unknown } = () => ({ status: 201, body: { proposalId: 'prop-9', items: [] } });

function answer(url: string, method: string): { status: number; body: unknown } {
  if (url.endsWith('/api/messages')) return { status: 200, body: { language: 'en', messages: labels } };
  if (url.endsWith('/api/team-space')) return { status: 200, body: { teamSpace: 'acme-payments', seed: 'seed-1' } };
  if (url.endsWith('/api/microcks/apis')) return { status: 200, body: [order] };
  if (url.endsWith('/api/microcks/apis/Order%20API/1.3')) return { status: 200, body: { apiName: 'Order API', apiVersion: '1.3', operations: [] } };
  if (method === 'POST' && url.endsWith('/api/proposals/microcks')) return generation();
  if (method === 'GET' && /\/api\/proposals\/prop-(9|0042)$/.test(url)) {
    return { status: 200, body: aProposal({ proposalId: url.split('/').pop()!, items: [anItem()], pendingCount: 1 }) };
  }
  if (url.endsWith('/api/proposals/open')) return { status: 200, body: { openProposals: 2, pendingItems: 7 } };
  if (url.endsWith('/coverage')) {
    return { status: 200, body: { operationCount: 1, withNominal: 1, withError: 0, techniques: [], operations: [], scenarios: { traced: 0, total: 0 } } };
  }
  return { status: 200, body: { entries: [], changes: [] } };
}

beforeEach(() => {
  asked = [];
  generation = () => ({ status: 201, body: { proposalId: 'prop-9', items: [] } });
  window.history.replaceState(null, '', '/');
  vi.stubGlobal('fetch', async (url: string, init?: { method?: string }) => {
    asked.push({ url, method: init?.method ?? 'GET' });
    const { status, body } = answer(url, init?.method ?? 'GET');
    return { ok: status < 400, status, statusText: 'Refused', json: async () => body };
  });
});
afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const tab = (name: string) => within(screen.getByRole('navigation', { name: 'Screens' })).getByRole('button', { name: new RegExp(`^${name}\\d*$`) });

const mount = async (host = '') => {
  const view = render(<App base="http://foundry" host={host} language="en" />);
  await act(async () => { await new Promise(resolve => setTimeout(resolve, 0)); });
  return view;
};

describe('App', () => {
  it('shows the Overview first, with a navigation to Generate, standalone grouped on the left', async () => {
    const { container } = await mount();
    expect(container.querySelector('.foundry')?.classList.contains('standalone')).toBe(true);
    expect(screen.getByRole('navigation', { name: 'Screens' }).classList.contains('grouped')).toBe(true);
    expect(tab('Overview').getAttribute('aria-current')).toBe('page');
    expect(container.querySelector('#waiting-title')?.textContent).toBe('Waiting for your decision');
    expect((container.querySelector('#generate-heading')?.closest('div[hidden]'))).not.toBeNull();
  });

  it('opens Generate from the navigation, keeping what was typed there when coming back', async () => {
    const { container } = await mount();
    fireEvent.click(tab('Generate'));
    expect(container.querySelector('#generate-heading')?.closest('div[hidden]')).toBeNull();
    expect(tab('Generate').getAttribute('aria-current')).toBe('page');
    expect(container.querySelector('#waiting-title')).toBeNull();
    await waitFor(() => expect((container.querySelector('#microcks-api') as HTMLSelectElement).options).toHaveLength(2));
    fireEvent.change(container.querySelector('#microcks-api') as HTMLElement, { target: { value: '0' } });
    fireEvent.click(tab('Overview'));
    expect(container.querySelector('#waiting-title')).not.toBeNull();
    fireEvent.click(tab('Generate'));
    expect((container.querySelector('#microcks-api') as HTMLSelectElement).value).toBe('0');
    expect(container.querySelector('.seed')?.textContent).toBe('seed-1');
  });

  it('opens on the screen the link names standalone', async () => {
    window.history.replaceState(null, '', '/#generate');
    const { container } = await mount();
    expect(container.querySelector('#generate-heading')?.closest('div[hidden]')).toBeNull();
    expect(container.querySelector('#waiting-title')).toBeNull();
  });

  it('opens on the Overview inside Microcks, its entries one row of tabs', async () => {
    window.history.replaceState(null, '', '/#generate');
    const { container } = await mount('microcks');
    expect(container.querySelector('.foundry')?.classList.contains('standalone')).toBe(false);
    expect(screen.getByRole('navigation', { name: 'Screens' }).classList.contains('grouped')).toBe(false);
    expect(container.querySelector('#waiting-title')).not.toBeNull();
  });

  it('opens the proposal Generate created on the Review, then its coverage on the Overview', async () => {
    const { container } = await mount();
    fireEvent.click(tab('Generate'));
    await waitFor(() => expect((container.querySelector('#microcks-api') as HTMLSelectElement).options).toHaveLength(2));
    fireEvent.change(container.querySelector('#microcks-api') as HTMLElement, { target: { value: '0' } });
    await waitFor(() => expect((container.querySelector('#generate') as HTMLButtonElement).disabled).toBe(false));
    fireEvent.click(container.querySelector('#generate') as HTMLElement);
    await waitFor(() => expect(container.querySelector('#review-heading')?.textContent).toBe('Review of the examples'));
    expect(tab('Review').getAttribute('aria-current')).toBe('page');
    expect(container.querySelector('#waiting-title')).toBeNull();
    expect(asked.some(call => call.url.endsWith('/api/proposals/prop-9'))).toBe(true);
    expect(asked.filter(call => call.method === 'POST').map(call => call.url)).toEqual(['http://foundry/api/proposals/microcks']);
    fireEvent.click(tab('Overview'));
    await waitFor(() => expect(asked.some(call => call.url.endsWith('/api/proposals/prop-9/coverage'))).toBe(true));
  });

  it('opens a review link, ?proposal=<id>#<operation item>, on the Review with that item selected, its coverage on the Overview', async () => {
    window.history.replaceState(null, '', '/?proposal=prop-0042#POST%20%2Fpayments%20201%20created');
    const { container } = await mount();
    expect(container.querySelector('#review-heading')?.textContent).toBe('Review of the examples');
    expect(container.querySelector('li.selected')?.id).toBe('POST /payments 201 created');
    fireEvent.click(tab('Overview'));
    await waitFor(() => expect(asked.some(call => call.url.endsWith('/api/proposals/prop-0042/coverage'))).toBe(true));
  });

  it('cannot open the Review without a proposal, and counts what waits for a decision beside it once there is one', async () => {
    const { container } = await mount();
    expect((tab('Review') as HTMLButtonElement).disabled).toBe(true);
    window.history.replaceState(null, '', '/?proposal=prop-0042');
    cleanup();
    await mount();
    await waitFor(() => expect(tab('Review').querySelector('.count')?.textContent).toBe('7'));
    expect(container).toBeDefined();
  });

  it('writes the refusal of a generation in the language of the page, on the refusal line', async () => {
    generation = () => ({ status: 403, body: { message: 'Pas à vous', reason: 'NotYours', parameters: ['Order API 1.3'] } });
    const { container } = await mount();
    fireEvent.click(tab('Generate'));
    await waitFor(() => expect((container.querySelector('#microcks-api') as HTMLSelectElement).options).toHaveLength(2));
    fireEvent.change(container.querySelector('#microcks-api') as HTMLElement, { target: { value: '0' } });
    await waitFor(() => expect((container.querySelector('#generate') as HTMLButtonElement).disabled).toBe(false));
    fireEvent.click(container.querySelector('#generate') as HTMLElement);
    await waitFor(() => expect(container.querySelector('#refusal')?.textContent).toBe('Not yours: Order API 1.3'));
    expect(container.querySelector('#generate-heading')?.closest('div[hidden]')).toBeNull();
  });
});

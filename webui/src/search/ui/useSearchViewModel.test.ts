import { act, cleanup, renderHook, waitFor } from '@testing-library/react';
import type { KeyboardEvent } from 'react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { CatalogueSearch } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useSearchViewModel } from './useSearchViewModel';

const labels = { 'ui.tab.overview': 'Overview', 'ui.tab.generate': 'Generate', 'ui.tab.review': 'Review', 'ui.tab.workflows': 'Workflows',
  'ui.tab.divergences': 'Contract vs traffic', 'ui.tab.audit': 'Audit', 'ui.tab.sources': 'Sources', 'ui.tab.context': 'Context',
  'ui.tab.settings': 'Settings', 'ui.tab.admin': 'AI providers' };
const order = { name: 'Order API', version: '1.3', owners: [], common: true, mine: false, changeable: true, labels: [] };
const key = (name: string) => ({ key: name, preventDefault: vi.fn() }) as unknown as KeyboardEvent<HTMLInputElement>;

const search = (overrides = {}, searchCatalogue: (text: string) => Promise<CatalogueSearch> = vi.fn(async () => ({ results: [], total: 0 }))) => {
  const onScreen = vi.fn();
  const onApi = vi.fn();
  const onFound = vi.fn();
  const microcksApis = vi.fn(async () => [order]);
  // One gateway for the screen, as app/ builds it once.
  const api = fakeFoundryApi({ microcksApis, searchCatalogue });
  const hook = renderHook(() => useSearchViewModel({ api, labels, page: document,
    disabled: { review: true }, onScreen, onApi, onFound, ...overrides }));
  return { hook, onScreen, onApi, onFound, microcksApis, searchCatalogue };
};

const payments = { api: 'acme-payments', version: '2.1.0', owner: { kind: 'team' as const, teams: ['payments-team'] } };
const refunds: CatalogueSearch = {
  results: [
    { kind: 'api', ...payments, api: 'refunds', operation: null, field: null },
    { kind: 'operation', ...payments, operation: 'refunds.get', field: null },
    { kind: 'field', ...payments, operation: 'refunds.get', field: 'refundId' }
  ],
  total: 60
};

describe('useSearchViewModel', () => {
  it('finds the screens that can open and the APIs of Microcks, read once when first used', async () => {
    const { hook, microcksApis } = search();
    act(() => hook.result.current.focus());
    act(() => hook.result.current.type('view'));
    // The Review needs a proposal: it is not offered.
    await waitFor(() => expect(hook.result.current.results.map(result => result.text)).toEqual(['Overview']));
    act(() => hook.result.current.type('order'));
    await waitFor(() => expect(hook.result.current.results.map(result => result.text)).toEqual(['Order API 1.3']));
    expect(hook.result.current.open).toBe(true);
    expect(microcksApis).toHaveBeenCalledTimes(1);
  });

  it('chooses a result with the arrow keys and opens it with Enter, then empties the field', async () => {
    const { hook, onScreen } = search();
    act(() => hook.result.current.type('w'));
    await waitFor(() => expect(hook.result.current.results.map(result => result.text)).toEqual(['Overview', 'Workflows']));
    act(() => hook.result.current.key(key('ArrowDown')));
    act(() => hook.result.current.key(key('ArrowDown')));
    act(() => hook.result.current.key(key('Enter')));
    expect(onScreen).toHaveBeenCalledWith('workflows');
    expect(hook.result.current.query).toBe('');
  });

  it('opens Generate with the API chosen, and reaches the field from anywhere with Ctrl+K', async () => {
    const { hook, onApi } = search();
    const field = document.createElement('input');
    document.body.append(field);
    hook.result.current.field.current = field;
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'k', ctrlKey: true }));
    expect(document.activeElement).toBe(field);
    act(() => hook.result.current.type('order'));
    await waitFor(() => expect(hook.result.current.results).toHaveLength(1));
    act(() => hook.result.current.choose(hook.result.current.results[0]!));
    expect(onApi).toHaveBeenCalledWith(order);
    field.remove();
  });

  // AC-02 of EP-001-S17: on a page of the portal, « / » typed outside a field puts the cursor in the search.
  describe('on a page of the portal, « / »', () => {
    afterEach(() => {
      cleanup();
      (document.activeElement as HTMLElement | null)?.blur();
    });
    const withField = (overrides = {}) => {
      const { hook } = search(overrides);
      const field = document.createElement('input');
      document.body.append(field);
      hook.result.current.field.current = field;
      return { hook, field };
    };
    const slash = (target: EventTarget, init: KeyboardEventInit = {}) => {
      const event = new KeyboardEvent('keydown', { key: '/', bubbles: true, composed: true, cancelable: true, ...init });
      target.dispatchEvent(event);
      return event;
    };

    it('typed outside a field puts the cursor in the search, without typing it there, and the field shows it', () => {
      const { hook, field } = withField({ slash: true });
      expect(hook.result.current.keys).toBe('/');
      const event = slash(document.body);
      expect(document.activeElement).toBe(field);
      expect(event.defaultPrevented).toBe(true);
      field.remove();
    });

    it('typed in a field, a text area, a list or an editable text, stays there', () => {
      const { field } = withField({ slash: true });
      for (const tag of ['input', 'textarea', 'select', 'div']) {
        const other = document.createElement(tag);
        if (tag === 'div') {
          other.setAttribute('contenteditable', 'true');
        }
        document.body.append(other);
        const event = slash(other);
        expect(document.activeElement).not.toBe(field);
        expect(event.defaultPrevented).toBe(false);
        other.remove();
      }
      field.remove();
    });

    it('typed in a field inside the shadow root of the element, stays there', () => {
      const { field } = withField({ slash: true });
      const host = document.createElement('div');
      document.body.append(host);
      const inside = host.attachShadow({ mode: 'open' }).appendChild(document.createElement('input'));
      const event = slash(inside);
      expect(document.activeElement).not.toBe(field);
      expect(event.defaultPrevented).toBe(false);
      host.remove();
      field.remove();
    });

    it('with a modifier key, does nothing', () => {
      const { field } = withField({ slash: true });
      slash(document.body, { ctrlKey: true });
      slash(document.body, { metaKey: true });
      slash(document.body, { altKey: true });
      expect(document.activeElement).not.toBe(field);
      field.remove();
    });

    it('on a tooling screen, does nothing, and the field shows Ctrl K', () => {
      const { hook, field } = withField();
      expect(hook.result.current.keys).not.toBe('/');
      const event = slash(document.body);
      expect(document.activeElement).not.toBe(field);
      expect(event.defaultPrevented).toBe(false);
      field.remove();
    });
  });

  it('shows what the catalogue found after the screens and before the APIs of Microcks, with what each is', async () => {
    const searchCatalogue = vi.fn(async () => refunds);
    const { hook } = search({}, searchCatalogue);
    act(() => hook.result.current.type(' refund '));
    await waitFor(() => expect(hook.result.current.results.map(result => result.text)).toEqual([
      'ui.search.result.api', 'ui.search.result.operation', 'ui.search.result.field'
    ]));
    expect(searchCatalogue).toHaveBeenCalledWith('refund');
    expect(hook.result.current.results.map(result => result.kind === 'catalogue' && result.what))
      .toEqual(['ui.search.kind.api', 'ui.search.kind.operation', 'ui.search.kind.field']);
    expect(hook.result.current.more).toBe('ui.search.more');
    hook.unmount();
  });

  it('opens the page of the name of the catalogue chosen, then empties the field', async () => {
    const { hook, onFound, onApi, onScreen } = search({}, vi.fn(async () => refunds));
    act(() => hook.result.current.type('refund'));
    await waitFor(() => expect(hook.result.current.results).toHaveLength(3));
    act(() => hook.result.current.choose(hook.result.current.results[2]!));
    expect(onFound).toHaveBeenCalledWith(refunds.results[2]);
    expect([onApi, onScreen].map(called => called.mock.calls.length)).toEqual([0, 0]);
    expect(hook.result.current.query).toBe('');
    hook.unmount();
  });

  it('drops an answer of the catalogue that comes after the text changed, and asks nothing for a blank text', async () => {
    let answerFirst: (found: CatalogueSearch) => void = () => undefined;
    const searchCatalogue = vi.fn((text: string) => text === 'refund'
      ? new Promise<CatalogueSearch>(resolve => { answerFirst = resolve; })
      : Promise.resolve<CatalogueSearch>({ results: [], total: 0 }));
    const { hook } = search({}, searchCatalogue);
    act(() => hook.result.current.type('   '));
    expect(searchCatalogue).not.toHaveBeenCalled();
    act(() => hook.result.current.type('refund'));
    act(() => hook.result.current.type('xyzzy'));
    answerFirst(refunds);
    await waitFor(() => expect(searchCatalogue.mock.calls.map(([text]) => text)).toEqual(['refund', 'xyzzy']));
    await act(() => Promise.resolve());
    expect(hook.result.current.results).toEqual([]);
    expect(hook.result.current.more).toBeNull();
    hook.unmount();
  });

  it('says nothing was found for the text typed, also when the catalogue does not answer', async () => {
    const searchCatalogue = vi.fn(async () => Promise.reject(new Error('unreachable')));
    const { hook } = search({ labels: { 'ui.search.noneFor': 'Aucun résultat pour « {0} »' } }, searchCatalogue);
    act(() => hook.result.current.type(' xyzzy '));
    await waitFor(() => expect(searchCatalogue).toHaveBeenCalledWith('xyzzy'));
    expect(hook.result.current.results).toEqual([]);
    expect(hook.result.current.none).toBe('Aucun résultat pour « xyzzy »');
    hook.unmount();
  });
});

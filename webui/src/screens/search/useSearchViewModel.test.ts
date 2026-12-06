import { act, renderHook, waitFor } from '@testing-library/react';
import type { KeyboardEvent } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useSearchViewModel } from './useSearchViewModel';

const labels = { 'ui.tab.overview': 'Overview', 'ui.tab.generate': 'Generate', 'ui.tab.review': 'Review', 'ui.tab.workflows': 'Workflows',
  'ui.tab.divergences': 'Contract vs traffic', 'ui.tab.audit': 'Audit', 'ui.tab.sources': 'Sources', 'ui.tab.context': 'Context',
  'ui.tab.settings': 'Settings', 'ui.tab.admin': 'AI providers' };
const order = { name: 'Order API', version: '1.3', owners: [], common: true, mine: false, changeable: true, labels: [] };
const key = (name: string) => ({ key: name, preventDefault: vi.fn() }) as unknown as KeyboardEvent<HTMLInputElement>;

const search = (overrides = {}) => {
  const onScreen = vi.fn();
  const onApi = vi.fn();
  const microcksApis = vi.fn(async () => [order]);
  const hook = renderHook(() => useSearchViewModel({ api: fakeFoundryApi({ microcksApis }), labels, page: document,
    disabled: { review: true }, onScreen, onApi, ...overrides }));
  return { hook, onScreen, onApi, microcksApis };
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
});

import { renderHook } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { useNavigationViewModel } from './useNavigationViewModel';

const labels = { 'ui.tab.overview': 'Overview', 'ui.tab.generate': 'Generate', 'ui.nav.build': 'Build', 'ui.screens': 'Screens' };

describe('useNavigationViewModel', () => {
  it('writes the entries in the language of the labels, the screen shown current', () => {
    const { result } = renderHook(() => useNavigationViewModel({ labels, screen: 'generate', grouped: true, onScreen: vi.fn() }));
    expect(result.current.home).toEqual({ screen: 'overview', text: 'Overview', current: false });
    expect(result.current.groups).toEqual([{ key: 'build', heading: 'Build', entries: [{ screen: 'generate', text: 'Generate', current: true }] }]);
    expect(result.current.label('ui.screens')).toBe('Screens');
  });

  it('lists the entries in one row inside a host page', () => {
    const { result } = renderHook(() => useNavigationViewModel({ labels, screen: 'overview', grouped: false, onScreen: vi.fn() }));
    expect(result.current.grouped).toBe(false);
    expect(result.current.groups.map(group => group.heading)).toEqual([null]);
  });
});

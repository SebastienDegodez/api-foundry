import { renderHook } from '@testing-library/react';
import { expect, it, vi } from 'vitest';
import { connections } from '../../shared/application/navigation';
import { useNavigationViewModel } from './useNavigationViewModel';

it('names the menu in the language of the labels, with the connections beside it but not inside a host page, which shows its own', () => {
  const links = connections({ setup: null });
  const shown = (inOneRow: boolean) => renderHook(() => useNavigationViewModel({ labels: { 'ui.screens': 'Écrans' }, entries: [], inOneRow, links, onScreen: vi.fn() })).result.current;
  expect(shown(false).label('ui.screens')).toBe('Écrans');
  expect([shown(false).links, shown(true).links]).toEqual([links, null]);
});

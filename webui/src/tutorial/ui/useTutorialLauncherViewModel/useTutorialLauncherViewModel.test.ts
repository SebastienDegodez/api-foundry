import { act, renderHook } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { useTutorialLauncherViewModel } from './useTutorialLauncherViewModel';

const labels = { 'ui.tutorial.page.audit': 'Tour of the Audit', 'ui.tutorial.steps': '{0} steps', 'ui.tutorial.journey.deliver.title': 'Deliver examples' };

describe('useTutorialLauncherViewModel', () => {
  it('offers the tour of the page open, then the main journeys', () => {
    const { result } = renderHook(() => useTutorialLauncherViewModel({ labels, screen: 'audit', standalone: true, onStart: vi.fn() }));
    expect(result.current.page).toMatchObject({ id: 'page:audit', title: 'Tour of the Audit', steps: '7 steps' });
    expect(result.current.journeys.map(choice => choice.id)).toEqual(['discover', 'deliver', 'traffic', 'fromTraffic', 'audit', 'workflows', 'setup']);
    expect(result.current.journeys[1]?.title).toBe('Deliver examples');
  });

  it('offers no page tour for a screen without one', () => {
    const { result } = renderHook(() => useTutorialLauncherViewModel({ labels, screen: 'admin', standalone: true, onStart: vi.fn() }));
    expect(result.current.page).toBeNull();
  });

  it('opens the menu, then starts the tour chosen and closes it', () => {
    const onStart = vi.fn();
    const { result } = renderHook(() => useTutorialLauncherViewModel({ labels, screen: 'audit', standalone: true, onStart }));
    act(() => result.current.onToggle());
    expect(result.current.open).toBe(true);
    act(() => result.current.onChoose('deliver'));
    expect(onStart).toHaveBeenCalledWith('deliver');
    expect(result.current.open).toBe(false);
  });

  it('closes the menu without starting anything', () => {
    const { result } = renderHook(() => useTutorialLauncherViewModel({ labels, screen: 'audit', standalone: true, onStart: vi.fn() }));
    act(() => result.current.onToggle());
    act(() => result.current.onDismiss());
    expect(result.current.open).toBe(false);
  });
});

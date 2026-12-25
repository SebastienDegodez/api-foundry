import { act, renderHook } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { useTutorialLauncherViewModel } from './useTutorialLauncherViewModel';

const labels = { 'ui.tutorial.page.audit': 'Tour of the Audit', 'ui.tutorial.steps': '{0} steps', 'ui.tutorial.journey.deliver.title': 'Deliver examples' };

describe('useTutorialLauncherViewModel', () => {
  it('offers the tour of the page open, then the main journeys', () => {
    const { result } = renderHook(() => useTutorialLauncherViewModel({ labels, screen: 'audit', standalone: true, onStart: vi.fn() }));
    expect(result.current.page).toMatchObject({ id: 'page:audit', title: 'Tour of the Audit', steps: '7 steps' });
    expect(result.current.journeys.map(choice => choice.id)).toEqual(['discover', 'portal', 'deliver', 'traffic', 'fromTraffic', 'audit', 'workflows', 'setup']);
    expect(result.current.journeys[2]?.title).toBe('Deliver examples');
  });

  it('offers the tour of the page of an API while one is open, and no journey of the portal inside a host page', () => {
    const api = renderHook(() => useTutorialLauncherViewModel({ labels, screen: 'api', standalone: true, onStart: vi.fn() })).result.current;
    expect(api.page).toMatchObject({ id: 'page:api', title: 'ui.tutorial.page.api' });
    const hosted = renderHook(() => useTutorialLauncherViewModel({ labels, screen: 'overview', standalone: false, onStart: vi.fn() })).result.current;
    expect(hosted.journeys.map(choice => choice.id)).not.toContain('portal');
  });

  it('offers no journey through a screen that cannot open', () => {
    const closed = { generate: true, sources: true, overview: false };
    const { result } = renderHook(() => useTutorialLauncherViewModel({ labels, screen: 'join', standalone: true, closed, onStart: vi.fn() }));
    expect(result.current.page?.id).toBe('page:join');
    expect(result.current.journeys.map(choice => choice.id)).toEqual(['portal', 'audit', 'workflows', 'setup']);
  });

  it('offers no page tour for a screen without one', () => {
    const { result } = renderHook(() => useTutorialLauncherViewModel({ labels, screen: 'onboarding', standalone: true, onStart: vi.fn() }));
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

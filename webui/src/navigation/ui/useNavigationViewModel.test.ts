import { renderHook } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { useNavigationViewModel } from './useNavigationViewModel';

const labels = { 'ui.tab.overview': 'Overview', 'ui.tab.generate': 'Generate', 'ui.nav.build': 'Build', 'ui.nav.configure': 'Configure', 'ui.nav.check': 'Check', 'ui.tab.divergences': 'Contract vs traffic', 'ui.tab.audit': 'Audit', 'ui.tab.sources': 'Sources', 'ui.tab.context': 'Context', 'ui.tab.settings': 'Settings', 'ui.nav.administration': 'Administration', 'ui.tab.admin': 'AI providers', 'ui.nav.portal': 'Portal', 'ui.tab.catalogue': 'Catalogue', 'ui.screens': 'Screens' };

describe('useNavigationViewModel', () => {
  it('writes the entries in the language of the labels, the screen shown current', () => {
    const { result } = renderHook(() => useNavigationViewModel({ labels, screen: 'generate', grouped: true, onScreen: vi.fn() }));
    expect(result.current.home).toEqual({ screen: 'overview', text: 'Overview', current: false, disabled: false, count: null });
    expect(result.current.groups).toEqual([{ key: 'portal', heading: 'Portal', entries: [{ screen: 'catalogue', text: 'Catalogue', current: false, disabled: false, count: null }] },
      { key: 'build', heading: 'Build', entries: [{ screen: 'generate', text: 'Generate', current: true, disabled: false, count: null }, { screen: 'review', text: 'ui.tab.review', current: false, disabled: false, count: null },
        { screen: 'workflows', text: 'ui.tab.workflows', current: false, disabled: false, count: null }] },
      { key: 'check', heading: 'Check', entries: [{ screen: 'divergences', text: 'Contract vs traffic', current: false, disabled: false, count: null },
        { screen: 'audit', text: 'Audit', current: false, disabled: false, count: null }] },
      { key: 'configure', heading: 'Configure', entries: [{ screen: 'sources', text: 'Sources', current: false, disabled: false, count: null },
        { screen: 'context', text: 'Context', current: false, disabled: false, count: null },
        { screen: 'settings', text: 'Settings', current: false, disabled: false, count: null }] },
      { key: 'administration', heading: 'Administration', entries: [{ screen: 'admin', text: 'AI providers', current: false, disabled: false, count: null },
        { screen: 'rights', text: 'ui.tab.rights', current: false, disabled: false, count: null }] },
      { key: 'account', heading: 'ui.nav.account', entries: [{ screen: 'my-agents', text: 'ui.tab.my-agents', current: false, disabled: false, count: null },
        { screen: 'tokens', text: 'ui.tab.tokens', current: false, disabled: false, count: null },
        { screen: 'join', text: 'ui.tab.join', current: false, disabled: false, count: null }] }]);
    expect(result.current.label('ui.screens')).toBe('Screens');
  });

  it('lists the entries in one row inside a host page', () => {
    const { result } = renderHook(() => useNavigationViewModel({ labels, screen: 'overview', grouped: false, onScreen: vi.fn() }));
    expect(result.current.grouped).toBe(false);
    expect(result.current.groups.map(group => group.heading)).toEqual([null]);
  });

  it('disables the Review without a proposal and shows what waits for a decision beside it', () => {
    const named = { ...labels, 'ui.tab.review': 'Review' };
    const { result } = renderHook(() => useNavigationViewModel({
      labels: named, screen: 'overview', grouped: true, onScreen: vi.fn(), disabled: { review: true }, counts: { review: 7 }
    }));
    expect(result.current.groups[1]?.entries.find(entry => entry.screen === 'review'))
      .toEqual({ screen: 'review', text: 'Review', current: false, disabled: true, count: 7 });
  });
});

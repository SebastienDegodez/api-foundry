import { renderHook } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { CompatibilityChange } from '../../shared/application/FoundryApi';
import { aCorrection } from '../../testing/fakeFoundryApi';
import { useCompatibilityDifferencesViewModel } from './useCompatibilityDifferencesViewModel';

const labels = {
  'ui.audit.source.kind.git': 'git',
  'ui.differences.source': 'Read from {0}',
  'ui.differences.compared': 'Compared by {0}',
  'ui.compatibility.version': 'version {0} → {1}',
  'ui.compatibility.verdict.breaking': 'Breaking',
  'ui.compatibility.verdict.compatible': 'Compatible',
  'ui.compatibility.request': 'request',
  'ui.differences.fact.required': 'required',
  'ui.differences.absent.required': 'optional',
  'ui.differences.absent.enum-value': 'no {0}',
  'ui.differences.fact.enum-value': 'enum value {0}',
  'ui.compatibility.none': 'Nothing changes',
  'ui.compatibility.unavailable': 'Cannot compare'
};
const email: CompatibilityChange = { operation: 'POST /payments', part: 'request', location: ['body', 'customer', 'email'], kind: 'required', value: '', sign: 'added', verdict: 'breaking' };
const paid: CompatibilityChange = { operation: 'GET /payments/{id}', part: '200', location: ['body', 'status'], kind: 'enum-value', value: 'PAID', sign: 'removed', verdict: 'compatible' };

describe('useCompatibilityDifferencesViewModel', () => {
  const setup = (changes: CompatibilityChange[], compatibility = 'breaking') => {
    const onBack = vi.fn();
    const onAudit = vi.fn();
    const preview = aCorrection({ compatibility: { algorithm: 'diff.classifier v1', compatibility, currentVersion: '1.0.0', suggestedVersion: '2.0.0', changes } });
    const hook = renderHook(() => useCompatibilityDifferencesViewModel({ labels, crumb: 'Audit', preview, onBack, onAudit }));
    return { vm: hook.result.current, onBack, onAudit };
  };

  it('writes one block per operation with its worst verdict and one row per classified change', () => {
    const { vm } = setup([email, paid]);
    expect(vm.api).toBe('Payments API 1.0.0');
    expect(vm.crumb).toBe('Audit');
    expect(vm.chips).toEqual({ source: 'Read from git', path: 'contracts/payments.yaml', compared: 'Compared by diff.classifier v1', version: 'version 1.0.0 → 2.0.0' });
    expect(vm.blocks).toEqual([
      { operation: 'POST /payments', verdict: 'breaking', text: '✕ Breaking', rows: [
        { key: '0', field: 'request · customer.email', contract: 'optional', proposed: 'required', verdict: 'breaking', text: '✕ Breaking' }] },
      { operation: 'GET /payments/{id}', verdict: 'compatible', text: '✓ Compatible', rows: [
        { key: '0', field: '200 · status', contract: 'enum value PAID', proposed: 'no PAID', verdict: 'compatible', text: '✓ Compatible' }] }]);
  });

  it('says nothing changes, or that the contracts could not be compared, when there is no change', () => {
    expect(setup([], 'unchanged').vm).toMatchObject({ blocks: [], none: 'Nothing changes' });
    expect(setup([], 'unavailable').vm.none).toBe('Cannot compare');
  });

  it('goes back to the preview and out to the screen that opened it', () => {
    const { vm, onBack, onAudit } = setup([email]);
    vm.back();
    vm.audit();
    expect(onBack).toHaveBeenCalledTimes(1);
    expect(onAudit).toHaveBeenCalledTimes(1);
  });
});

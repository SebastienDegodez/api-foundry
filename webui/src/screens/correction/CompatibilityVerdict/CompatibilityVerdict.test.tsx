import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CompatibilityVerdict } from './CompatibilityVerdict';

const label = (key: string) => `[${key}]`;
const compatibility = { algorithm: 'diff.classifier v1', verdict: 'risky', text: 'Risky', changes: [], none: true };

afterEach(cleanup);

describe('CompatibilityVerdict', () => {
  it('links to the field-level differences only when there are some, out of reach while leaving', () => {
    const showDifferences = vi.fn();
    const view = render(
      <CompatibilityVerdict label={label} compatibility={compatibility} differencesLink leaving={{ disabled: false }} showDifferences={showDifferences} />
    );
    fireEvent.click(view.getByText('[ui.correction.differencesLink]'));
    expect(showDifferences).toHaveBeenCalledTimes(1);
    expect(view.getByText('[ui.compatibility.none]')).toBeTruthy();
    view.rerender(
      <CompatibilityVerdict label={label} compatibility={compatibility} differencesLink leaving={{ disabled: true }} showDifferences={showDifferences} />
    );
    expect((view.getByText('[ui.correction.differencesLink]') as HTMLButtonElement).disabled).toBe(true);
    view.rerender(
      <CompatibilityVerdict label={label} compatibility={compatibility} differencesLink={false} leaving={{ disabled: false }} showDifferences={showDifferences} />
    );
    expect(view.queryByText('[ui.correction.differencesLink]')).toBeNull();
  });
});

import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { PreviewHeading } from './PreviewHeading';

const label = (key: string) => `[${key}]`;
const pullRequest = { text: 'Open PR', disabled: false, open: () => {} };

afterEach(cleanup);

describe('PreviewHeading', () => {
  it('approves until the proposal is approved, then offers the archive in its place', () => {
    const approve = vi.fn();
    const view = render(<PreviewHeading label={label} back={() => {}} delivery={{ kind: 'approve', disabled: false, approve }} pullRequest={pullRequest} />);
    fireEvent.click(view.getByText('[ui.approve]'));
    expect(approve).toHaveBeenCalledTimes(1);
    view.rerender(<PreviewHeading label={label} back={() => {}} delivery={{ kind: 'download', href: '/archive' }} pullRequest={pullRequest} />);
    expect(view.queryByText('[ui.approve]')).toBeNull();
    expect(view.container.querySelector('.actions a.button[data-download]')?.getAttribute('href')).toBe('/archive');
  });
});

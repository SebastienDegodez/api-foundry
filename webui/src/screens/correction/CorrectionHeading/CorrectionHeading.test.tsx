import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CorrectionHeading } from './CorrectionHeading';

const label = (key: string) => `[${key}]`;

afterEach(cleanup);

describe('CorrectionHeading', () => {
  it('downloads the fixed contract, and offers the pull request only when there is one to open', () => {
    const download = vi.fn();
    const open = vi.fn();
    const view = render(
      <CorrectionHeading label={label} back={() => {}} leaving={{ disabled: false }} download={download} pullRequest={{ text: 'Open PR', disabled: false, open }} />
    );
    fireEvent.click(view.getByText('[ui.correction.download]'));
    fireEvent.click(view.getByText('Open PR'));
    expect(download).toHaveBeenCalledTimes(1);
    expect(open).toHaveBeenCalledTimes(1);
    view.rerender(<CorrectionHeading label={label} back={() => {}} leaving={{ disabled: true }} download={download} pullRequest={null} />);
    expect(view.queryByText('Open PR')).toBeNull();
    expect((view.getByText('[ui.back]') as HTMLButtonElement).disabled).toBe(true);
  });
});

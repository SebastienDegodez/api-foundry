import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { PreviewChips } from './PreviewChips';

const label = (key: string) => `[${key}]`;
const chips = { proposedBy: 'schema.example v1', noAi: false };

afterEach(cleanup);

describe('PreviewChips', () => {
  it('leaves out the target without a repository', () => {
    const { container } = render(<PreviewChips label={label} chips={chips} target={null} />);
    expect(container.querySelectorAll('.chips')).toHaveLength(1);
  });

  it('hands the repository and the base branch picked to the ViewModel', () => {
    const choose = vi.fn();
    const setBase = vi.fn();
    const options = [{ value: 'github:acme/payments', text: 'acme/payments' }, { value: 'github:acme/orders', text: 'acme/orders' }];
    const { container } = render(<PreviewChips label={label} chips={chips}
      target={{ value: options[0]!.value, options, choose, base: 'main', setBase, disabled: false, branch: null }} />);
    fireEvent.change(container.querySelector('#pull-request-target')!, { target: { value: 'github:acme/orders' } });
    fireEvent.change(container.querySelector('#pull-request-base')!, { target: { value: 'develop' } });
    expect([choose.mock.calls, setBase.mock.calls]).toEqual([[['github:acme/orders']], [['develop']]]);
  });
});

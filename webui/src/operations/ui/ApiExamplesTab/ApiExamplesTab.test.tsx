import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { ApiExamplesTab } from './ApiExamplesTab';

afterEach(cleanup);

const label = (key: string) => `[${key}]`;

describe('ApiExamplesTab', () => {
  it('titles the examples of each operation by its verb, its path and its name', () => {
    const vm = { label, examples: [{ key: 'POST /refunds', operation: 'refunds.create', verb: 'POST', path: '/refunds', title: 'Exemples', subtitle: null,
      reviewed: [], automatic: [] }] } as unknown as OperationPageViewModel;
    render(<ApiExamplesTab vm={vm} />);
    expect(screen.getByRole('region', { name: 'POST /refundsrefunds.create' })).toBeTruthy();
  });

  it('says the API has no example delivered yet', () => {
    render(<ApiExamplesTab vm={{ label, examples: [] } as unknown as OperationPageViewModel} />);
    expect(screen.getByText('[ui.api.examples.none]')).toBeTruthy();
  });
});

import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { someGraphQlOperations } from '../../../testing/fakeFoundryApi';
import { graphQlOperationsView } from '../../application/graphQl';
import { GraphQlOperationsPanel } from './GraphQlOperationsPanel';

afterEach(cleanup);

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const view = (overrides = {}) => graphQlOperationsView(label, someGraphQlOperations(overrides));

describe('GraphQlOperationsPanel', () => {
  it('shows the queries, the modifications and the subscriptions apart, and opens the one chosen', () => {
    const choose = vi.fn();
    render(<GraphQlOperationsPanel vm={{ label, operations: view(), choose }} />);
    expect(within(screen.getByRole('region', { name: 'ui.graphql.queries' })).getByRole('listitem').textContent).toBe('filmUn film, par son identifiant');
    expect(within(screen.getByRole('region', { name: 'ui.graphql.mutations' })).getByRole('listitem').textContent).toBe('addReviewui.graphql.deprecated');
    const subscriptions = screen.getByRole('region', { name: 'ui.graphql.subscriptions' });
    expect(subscriptions.textContent).toContain('ui.graphql.subscriptions.text');
    expect(within(subscriptions).queryByRole('button')).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'film' }));
    expect(choose).toHaveBeenCalledWith('QUERY film');
    expect(screen.queryByRole('status')).toBeNull();
  });

  it('says a schema Foundry could not read, and nothing of subscriptions there are none of', () => {
    render(<GraphQlOperationsPanel vm={{ label, operations: view({ reading: 'unreadable', subscriptions: [] }), choose: vi.fn() }} />);
    expect(screen.getByRole('status').textContent).toBe('ui.graphql.reading.unreadable');
    expect(screen.queryByRole('region', { name: 'ui.graphql.subscriptions' })).toBeNull();
  });

  it('shows nothing before Foundry answered', () => {
    expect(render(<GraphQlOperationsPanel vm={{ label, operations: null, choose: vi.fn() }} />).container.innerHTML).toBe('');
  });
});

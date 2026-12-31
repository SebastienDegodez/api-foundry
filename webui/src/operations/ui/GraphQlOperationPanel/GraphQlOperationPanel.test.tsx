import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { aGraphQlExample, aGraphQlField, aGraphQlOperation } from '../../../testing/fakeFoundryApi';
import { graphQlOperationView } from '../../application/graphQl';
import type { GraphQlOperationViewModel } from '../useGraphQlOperationViewModel/useGraphQlOperationViewModel';
import { GraphQlOperationPanel } from './GraphQlOperationPanel';

afterEach(cleanup);

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const page = aGraphQlOperation();
const detail = page.detail!;
const type = (name: string, field: string, leftOut = 0) => ({ name, description: null, fields: { shown: [aGraphQlField(field, 'Int')], leftOut } });

function vm(overrides: Partial<typeof detail> = {}, more: Partial<GraphQlOperationViewModel> = {}): GraphQlOperationViewModel {
  const operation = graphQlOperationView(label, { ...page, detail: { ...detail, ...overrides } });
  return {
    label, operation, type: operation.types.choices[0] ?? null, chooseType: vi.fn(), input: operation.inputs.choices[0] ?? null, chooseInput: vi.fn(),
    example: operation.mock?.examples[0] ?? null, chooseExample: vi.fn(), copy: vi.fn(), copied: null, ...more
  };
}

describe('GraphQlOperationPanel', () => {
  it('shows the arguments, the result, and the only type without a choice', () => {
    render(<GraphQlOperationPanel vm={vm()} />);
    expect(screen.getByText('Un film, par son identifiant')).toBeTruthy();
    expect(within(screen.getByRole('table', { name: 'ui.graphql.sent' })).getAllByRole('rowheader').map(cell => cell.textContent)).toEqual(['id']);
    const received = screen.getByRole('region', { name: 'ui.graphql.received' });
    expect(within(received).getByText('ui.graphql.nullable')).toBeTruthy();
    expect(within(received).getByText('Un film de cinéma')).toBeTruthy();
    expect(within(received).getByRole('table', { name: 'ui.graphql.fieldsOf Film' }).textContent).toContain('titleString!ui.graphql.required');
    expect(screen.queryByRole('radio')).toBeNull();
    expect(screen.queryByRole('region', { name: 'ui.graphql.inputs' })).toBeNull();
  });

  it('lets the person choose the type received and the input type to read, and counts what is not shown', () => {
    const several = vm({
      arguments: { shown: detail.arguments.shown, leftOut: 1 },
      inputs: { choices: [type('Filter', 'and'), type('Range', 'from')], leftOut: 0 },
      types: { choices: [type('Film', 'title', 3), type('Director', 'name')], leftOut: 2 },
      result: aGraphQlField('search', '[SearchResult!]!', { deprecation: 'lisez film' })
    });
    render(<GraphQlOperationPanel vm={several} />);
    fireEvent.click(within(screen.getByRole('region', { name: 'ui.graphql.received' })).getByRole('radio', { name: 'Director' }));
    expect(several.chooseType).toHaveBeenCalledWith('Director');
    fireEvent.click(within(screen.getByRole('region', { name: 'ui.graphql.inputs' })).getByRole('radio', { name: 'Range' }));
    expect(several.chooseInput).toHaveBeenCalledWith('Range');
    expect(screen.getAllByText(/^ui.graphql.leftOut/).map(text => text.textContent)).toEqual(['ui.graphql.leftOut 1', 'ui.graphql.leftOut 2', 'ui.graphql.leftOut 3']);
    expect(screen.getByText('ui.graphql.deprecation.reason lisez film')).toBeTruthy();
  });

  it('copies each text of the call by its own button, and says which one is copied', () => {
    const shown = vm({}, { copied: 'curl' });
    render(<GraphQlOperationPanel vm={shown} />);
    fireEvent.click(screen.getByRole('button', { name: 'ui.graphql.call.copy.variables' }));
    expect(shown.copy).toHaveBeenCalledWith(expect.objectContaining({ key: 'variables', text: '{}' }));
    expect(screen.getByRole('figure', { name: 'ui.graphql.call.query' }).textContent).toContain('query film {');
    expect(within(screen.getByRole('figure', { name: 'ui.graphql.call.curl' })).getByRole('status').textContent).toBe('ui.graphql.call.copied');
    expect(within(screen.getByRole('figure', { name: 'ui.graphql.call.query' })).getByRole('status').textContent).toBe('');
  });

  it('says that nothing is sent, and shows neither a type for a value nor a call too large', () => {
    render(<GraphQlOperationPanel vm={vm({ arguments: { shown: [], leftOut: 0 }, types: { choices: [], leftOut: 0 }, call: null })} />);
    expect(screen.getByText('ui.graphql.sent.none')).toBeTruthy();
    expect(screen.getByText('ui.graphql.call.none')).toBeTruthy();
    expect([screen.queryByRole('table'), screen.queryByRole('figure')]).toEqual([null, null]);
  });

  it('says what Foundry could not read, without table nor call, and nothing before it answered', () => {
    const operation = graphQlOperationView(label, { ...page, reading: 'unreadable', detail: null });
    const { container, rerender } = render(<GraphQlOperationPanel vm={vm({}, { operation, type: null, input: null })} />);
    expect(screen.getByRole('status').textContent).toBe('ui.graphql.reading.unreadable');
    expect(screen.queryByRole('region')).toBeNull();
    expect(screen.queryByRole('article')).toBeNull();
    rerender(<GraphQlOperationPanel vm={vm({}, { operation: null })} />);
    expect(container.innerHTML).toBe('');
  });

  it('keeps the examples of the mock beside the reason when Foundry could not read the schema', () => {
    const mock = { dispatch: 'first' as const, examples: [aGraphQlExample()], leftOut: 0 };
    const operation = graphQlOperationView(label, { ...page, reading: 'unreadable', detail: null, mock });
    render(<GraphQlOperationPanel vm={vm({}, { operation, type: null, input: null, example: operation.mock!.examples[0]! })} />);
    expect(screen.getByText('ui.graphql.reading.unreadable').getAttribute('role')).toBe('status');
    expect(screen.getByRole('region').getAttribute('aria-labelledby')).toBe('graphql-examples');
    expect(screen.getByRole('figure', { name: 'ui.graphql.examples.query' })).toBeTruthy();
  });
});

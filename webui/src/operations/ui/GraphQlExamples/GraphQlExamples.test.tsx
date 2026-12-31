import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { GraphQlMock } from '../../../shared/kernel/foundry';
import { aGraphQlExample, aGraphQlOperation } from '../../../testing/fakeFoundryApi';
import { graphQlOperationView } from '../../application/graphQl';
import { GraphQlExamples, type GraphQlExamplesProps } from './GraphQlExamples';

afterEach(cleanup);

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');

function vm(mock: Partial<GraphQlMock>, copied: string | null = null): GraphQlExamplesProps['vm'] {
  const operation = graphQlOperationView(label, aGraphQlOperation({ mock: { dispatch: 'arguments', examples: [aGraphQlExample()], leftOut: 0, ...mock } }));
  return { label, operation, example: operation.mock?.examples[0] ?? null, chooseExample: vi.fn(), copy: vi.fn(), copied };
}

describe('GraphQlExamples', () => {
  it('shows the only example without a choice, each text with its own button, and says which one is copied', () => {
    const shown = vm({}, 'example-curl');
    render(<GraphQlExamples vm={shown} />);
    const region = within(screen.getByRole('region', { name: 'ui.graphql.examples' }));
    expect(region.queryByRole('radio')).toBeNull();
    expect(region.getByText('un film')).toBeTruthy();
    expect(region.getByText('ui.channels.examples.notReviewed')).toBeTruthy();
    expect(region.getByText('ui.graphql.answered.itself')).toBeTruthy();
    expect(region.getByText('ui.graphql.mock.arguments ui.graphql.mock.fields')).toBeTruthy();
    fireEvent.click(region.getByRole('button', { name: 'ui.graphql.examples.copy.query' }));
    expect(shown.copy).toHaveBeenCalledWith(expect.objectContaining({ key: 'example-query' }));
    expect(region.getAllByRole('status').map(status => status.textContent)).toEqual(['', '', '', 'ui.graphql.call.copied']);
    expect(region.queryByRole('link')).toBeNull();
  });

  it('lets the person choose an example, and opens the one shown in Microcks', () => {
    const several = vm({ examples: [aGraphQlExample({ microcksUrl: 'https://microcks/#/film' }), aGraphQlExample({ name: 'un autre' })], leftOut: 1 });
    render(<GraphQlExamples vm={several} />);
    fireEvent.click(within(screen.getByRole('group', { name: 'ui.graphql.examples.choose' })).getByRole('radio', { name: 'un autre' }));
    expect(several.chooseExample).toHaveBeenCalledWith('1');
    expect(screen.getByRole('link', { name: 'ui.graphql.examples.openInMicrocks' }).getAttribute('href')).toBe('https://microcks/#/film');
    expect(screen.getByText('ui.channels.examples.leftOut.one')).toBeTruthy();
  });

  it('says that the mock has nothing to answer, and shows nothing before Foundry answered', () => {
    const { container, rerender } = render(<GraphQlExamples vm={vm({ examples: [] })} />);
    expect(screen.getByText('ui.graphql.examples.none')).toBeTruthy();
    expect(screen.queryByRole('figure')).toBeNull();
    rerender(<GraphQlExamples vm={{ ...vm({}), operation: null }} />);
    expect(container.innerHTML).toBe('');
  });

  it('marks a reviewed example, and a call the mock does not answer with it', () => {
    const classes = () => ['ui.channels.examples', 'ui.graphql.answered'].map(key => screen.getByText(new RegExp(`^${key}\\.`)).className);
    render(<GraphQlExamples vm={vm({ examples: [aGraphQlExample({ reviewed: true, answered: 'nothing' })] })} />);
    expect(classes()).toEqual(['standing reviewed', 'answer unanswered']);
    cleanup();
    render(<GraphQlExamples vm={vm({})} />);
    expect(classes()).toEqual(['standing', 'answer']);
  });
});

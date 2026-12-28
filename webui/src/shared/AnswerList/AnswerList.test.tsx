import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { AnswersView } from '../kernel/answers';
import { AnswerList } from './AnswerList';

afterEach(cleanup);

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const rows = [{ name: 'id', type: 'chaîne', rule: 'requis', meaning: { deprecated: null, description: null, values: [] } }];
const shown = (answers: AnswersView) => render(<><h4 id="title">Réponses</h4><AnswerList label={label} labelledBy="title" operation="POST /refunds" answers={answers} /></>);

describe('AnswerList', () => {
  it('opens the fields of the response to open, and keeps the others closed under their status', () => {
    shown({ note: null, lines: [
      { status: '201', description: 'Créé', content: 'objet', rows, opened: true },
      { status: '422', description: null, content: 'objet', rows, opened: false },
      { status: '204', description: null, content: 'Aucun contenu', rows: [], opened: false }
    ] });
    const [created, refused, empty] = within(screen.getByRole('list', { name: 'Réponses' })).getAllByRole('listitem') as [HTMLElement, HTMLElement, HTMLElement];
    const table = within(created).getByRole('table', { name: 'ui.operations.answers.of 201' });
    expect(within(table).getByRole('row', { name: 'id chaîne requis' })).toBeTruthy();
    expect(within(created).getByRole<HTMLDetailsElement>('group').open).toBe(true);
    expect(within(refused).getByRole<HTMLDetailsElement>('group').open).toBe(false);
    expect(empty.textContent).toBe('204 Aucun contenu');
    expect(within(empty).queryByRole('group')).toBeNull();
  });

  it('shows the sentence that stands for the responses', () => {
    shown({ note: 'Le contrat ne déclare aucune réponse.', lines: [] });
    expect(screen.getByText('Le contrat ne déclare aucune réponse.')).toBeTruthy();
    expect(screen.queryByRole('list')).toBeNull();
  });
});

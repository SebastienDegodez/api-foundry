import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { MessageContent } from './MessageContent';

afterEach(cleanup);

const label = (key: string) => key;

describe('MessageContent', () => {
  it('shows what the content is, then its fields', () => {
    render(<MessageContent label={label} title="Contenu" content={{ text: 'objet', rows: [{ name: 'id', type: 'chaîne', rule: 'requis', meaning: { deprecated: null, description: null, values: [] } }] }} />);
    expect(screen.getByRole('heading', { name: 'Contenu' })).toBeTruthy();
    expect(within(screen.getByRole('table', { name: 'Contenu' })).getByRole('row', { name: 'id chaîne requis' })).toBeTruthy();
  });

  it('shows no table without field', () => {
    render(<MessageContent label={label} title="Contenu" content={{ text: 'Décrit en Avro', rows: [] }} />);
    expect(screen.getByText('Décrit en Avro')).toBeTruthy();
    expect(screen.queryByRole('table')).toBeNull();
  });
});

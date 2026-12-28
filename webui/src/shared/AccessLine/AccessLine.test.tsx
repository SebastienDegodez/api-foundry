import { render, screen } from '@testing-library/react';
import { expect, it } from 'vitest';
import { AccessLine } from './AccessLine';

it('names the authentication of the operation', () => {
  render(<AccessLine label={key => key} access="OAuth 2" />);
  expect(screen.getByRole('term').textContent).toBe('ui.operations.access');
  expect(screen.getByRole('definition').textContent).toBe('OAuth 2');
});

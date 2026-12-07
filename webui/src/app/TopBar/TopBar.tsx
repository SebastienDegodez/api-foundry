import type { ReactNode } from 'react';
import type { Label } from '../../shared/application/labels';
import lockup from '../brand/lockup.svg?raw';

export type TopBarProps = {
  standalone: boolean;
  label: Label;
  teamSpace: string | undefined;
  children?: ReactNode;
};

// The top bar of the page: the brand, the team space and, standalone, the search.
export const TopBar = ({ standalone, label, teamSpace, children }: TopBarProps) => (
  <header className="top-bar">
    {standalone ? (
      // The API Foundry lockup (DESIGN.md): the marine parts follow the ink colour, the orange stays.
      <h1 className="brand logo" dangerouslySetInnerHTML={{ __html: lockup }} />
    ) : (
      <h1 className="brand">API Foundry</h1>
    )}
    <span className="space-label">{label('ui.overview.space')}</span>
    <span id="space" className="space">{teamSpace ?? '—'}</span>
    {children}
  </header>
);

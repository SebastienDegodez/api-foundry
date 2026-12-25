import type { ReactNode } from 'react';
import type { Label } from '../../shared/kernel/labels';
import lockup from '../brand/lockup.svg?raw';

export type TopBarProps = {
  standalone: boolean;
  label: Label;
  teamSpace: string | undefined;
  // The choice of the team space, in place of its name, for a person who belongs to several.
  picker?: ReactNode;
  // How to join another team space, beside the one they work in.
  join?: ReactNode;
  onHome?: (() => void) | undefined;
  // On a page of the portal (EP-001-S17): its name and its entries, in place of the team space.
  portal?: ReactNode;
  children?: ReactNode;
};

// The top bar of the page: the brand, the team space (or, on a page of the portal, its entries) and, standalone, the
// search.
export const TopBar = ({ standalone, label, teamSpace, picker, join, onHome, portal, children }: TopBarProps) => (
  <header className="top-bar">
    {standalone ? (
      // The API Foundry lockup (DESIGN.md): the marine parts follow the ink colour, the orange stays.
      // A click on it returns to the home screen.
      <h1 className="brand logo">
        <button type="button" className="home" aria-label="API Foundry" onClick={() => onHome?.()}
          dangerouslySetInnerHTML={{ __html: lockup }} />
      </h1>
    ) : (
      <h1 className="brand">API Foundry</h1>
    )}
    {portal ?? picker ?? (
      <>
        <span className="space-label">{label('ui.overview.space')}</span>
        <span id="space" className="space">{teamSpace ?? '—'}</span>
      </>
    )}
    {portal ? null : join}
    {children}
  </header>
);

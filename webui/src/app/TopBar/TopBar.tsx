import type { ReactNode } from 'react';
import type { Label } from '../../shared/kernel/labels';
import lockup from '../brand/lockup.svg?raw';
import { SkipLink } from '../SkipLink/SkipLink';

export type TopBarProps = {
  standalone: boolean;
  label: Label;
  // The button of the menu, on a narrow screen.
  menu?: ReactNode;
  onHome?: (() => void) | undefined;
  // Where the person is, beside the brand: their team, or the portal of their company for a partner.
  place?: ReactNode;
  // The entries the company shares, then the search.
  children?: ReactNode;
  account?: ReactNode;
};

// The top bar, the same on every page: the brand, the team, what the company shares, the search and the account of the person.
export const TopBar = ({ standalone, label, menu, onHome, place, children, account }: TopBarProps) => (
  <>
    {standalone ? <SkipLink label={label} /> : null}
    <header className="top-bar">
      {menu}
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
      {place}
      {children}
      {account}
    </header>
  </>
);

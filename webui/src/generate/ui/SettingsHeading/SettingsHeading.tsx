import type { ReactNode } from 'react';

export type SettingsHeadingProps = { title: string; children: ReactNode };

// The heading of the settings of the kind chosen, with its actions on the right.
export const SettingsHeading = ({ title, children }: SettingsHeadingProps) => (
  <div className="settings-heading">
    <h3>{title}</h3>
    <div className="actions">{children}</div>
  </div>
);

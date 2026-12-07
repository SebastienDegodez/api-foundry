import type { HeadingAction } from '../useOverviewViewModel';

export type OverviewHeadingProps = { tagline: string; actions: HeadingAction[] };

// The heading of the Overview: what Foundry does, and the actions that open the Audit and Generate screens.
export const OverviewHeading = ({ tagline, actions }: OverviewHeadingProps) => (
  <header className="heading">
    <p className="tagline">{tagline}</p>
    {actions.length > 0 ? (
      <div className="actions">
        {actions.map(action => (
          <button key={action.id} id={action.id} type="button" className={action.primary ? 'primary' : 'secondary'}
            onClick={action.run}>{action.text}</button>
        ))}
      </div>
    ) : null}
  </header>
);

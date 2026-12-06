import type { AdminViewModel } from '../useAdminViewModel';

export type CrumbsProps = Pick<AdminViewModel, 'label' | 'back'>;

// The crumbs of the Administration screen, with the link back to the Context of a team space when one is named.
export const Crumbs = ({ label, back }: CrumbsProps) => (
  <p className="crumbs">
    {label('ui.admin.crumbs')}
    {back ? (
      <>
        {' · '}
        <a href="#context" onClick={back.open}>{back.text}</a>
      </>
    ) : null}
  </p>
);

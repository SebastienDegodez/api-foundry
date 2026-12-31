import type { Label } from '../../shared/kernel/labels';

// The id of the content of a page, the main element the link leads to: focusable, so that the reading goes on from there.
export const CONTENT = 'content';

// The first link of a page (RGAA 12.7): past the top bar and the menu, to the content. The address stays: its hash names the screen.
export const SkipLink = ({ label }: { label: Label }) => (
  <a className="skip-link" href={`#${CONTENT}`} onClick={event => {
    event.preventDefault();
    (event.currentTarget.getRootNode() as Document | ShadowRoot).getElementById(CONTENT)?.focus();
  }}>{label('ui.top.skip')}</a>
);

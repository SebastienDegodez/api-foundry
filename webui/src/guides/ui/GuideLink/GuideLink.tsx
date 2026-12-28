import type { ComponentProps } from 'react';
import { openedAddress } from '../../application/guides';

// A link a team wrote: another site, opened in a tab of its own; the words alone when it leads nowhere from here.
export const GuideLink = ({ href, children }: Pick<ComponentProps<'a'>, 'href' | 'children'>) => {
  const address = openedAddress(href);
  return address === null ? <span>{children}</span> : <a href={address} target="_blank" rel="noopener noreferrer">{children}</a>;
};

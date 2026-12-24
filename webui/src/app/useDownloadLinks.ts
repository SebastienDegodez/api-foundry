import { useEffect, useEffectEvent, useRef, type RefObject } from 'react';
import { saveWithSession } from '../shared/infrastructure/download';
import { bearerToken, type Session } from '../shared/infrastructure/session';
import { refusalOf, type Refusal } from '../shared/kernel/labels';

// Inside a host page, a download link (`a[data-download]`) of the element given fetches its file with the host's session
// instead of leaving the page (E5.6), and so does a person who belongs to several team spaces, for the one they work in: a
// link followed names none. Standalone without a session, in their only team space, the link is followed.
export function useDownloadLinks<T extends HTMLElement>(
  host: string,
  session: Session | undefined,
  teamSpace: string | undefined,
  onRefusal: (refusal: Refusal) => void
): RefObject<T | null> {
  const frame = useRef<T>(null);
  const download = useEffectEvent((event: MouseEvent) => {
    const link = (event.target as Element).closest?.('a[data-download]') as HTMLAnchorElement | null;
    if (!link || (host !== 'microcks' && !session && !teamSpace)) {
      return;
    }
    event.preventDefault();
    bearerToken(session, host)
      .then(token => saveWithSession(link.href, token, teamSpace))
      .catch((error: unknown) => onRefusal(refusalOf(error)));
  });
  useEffect(() => {
    const element = frame.current;
    if (!element) {
      return;
    }
    const listener = (event: MouseEvent) => download(event);
    element.addEventListener('click', listener);
    return () => element.removeEventListener('click', listener);
  }, []);
  return frame;
}

import { useEffect, useEffectEvent, useRef, type RefObject } from 'react';
import { saveWithSession } from '../adapters/download';
import { bearerToken, type Session } from '../adapters/session';
import { refusalOf, type Refusal } from '../usecases/labels';

// Inside a host page, a download link (`a[data-download]`) of the element given fetches its file with the host's session
// instead of leaving the page (E5.6). Standalone without a session, the link is followed.
export function useDownloadLinks<T extends HTMLElement>(
  host: string,
  session: Session | undefined,
  onRefusal: (refusal: Refusal) => void
): RefObject<T | null> {
  const frame = useRef<T>(null);
  const download = useEffectEvent((event: MouseEvent) => {
    const link = (event.target as Element).closest?.('a[data-download]') as HTMLAnchorElement | null;
    if (!link || (host !== 'microcks' && !session)) {
      return;
    }
    event.preventDefault();
    bearerToken(session, host)
      .then(token => saveWithSession(link.href, token))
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

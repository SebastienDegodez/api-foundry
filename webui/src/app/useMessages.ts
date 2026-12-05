import { useEffect, useRef, useState } from 'react';
import type { FoundryApi } from '../ports/FoundryApi';
import type { Labels } from '../usecases/labels';

export type Speech = { labels: Labels; language: string };

// The labels of the language asked, again at each change of language; an answer that arrives after a newer request
// is dropped. Until they arrive, no label is known and the keys show.
export function useMessages(api: FoundryApi, wanted: string): Speech & { refusal: string } {
  const [speech, setSpeech] = useState<Speech>({ labels: {}, language: wanted });
  const [refusal, setRefusal] = useState('');
  const asked = useRef('');

  useEffect(() => {
    let current = true;
    asked.current = wanted;
    api.messages().then(
      body => {
        if (current) {
          setSpeech({ labels: body.messages, language: body.language });
          setRefusal('');
        }
      },
      (error: unknown) => {
        if (current) {
          setRefusal(error instanceof Error ? error.message : String(error));
        }
      }
    );
    return () => {
      current = false;
    };
  }, [api, wanted]);

  return { ...speech, refusal };
}

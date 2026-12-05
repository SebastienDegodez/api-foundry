import { useEffect, useRef, useState } from 'react';
import { FoundryRefusal, type FoundryApi } from '../ports/FoundryApi';
import type { Labels, Refusal } from '../usecases/labels';

export type Speech = { labels: Labels; language: string };

// The labels of the language asked, again at each change of language; an answer that arrives after a newer request
// is dropped. Until they arrive, no label is known and the keys show.
export function useMessages(api: FoundryApi, wanted: string): Speech & { refusal: Refusal | null } {
  const [speech, setSpeech] = useState<Speech>({ labels: {}, language: wanted });
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const asked = useRef('');

  useEffect(() => {
    let current = true;
    asked.current = wanted;
    api.messages().then(
      body => {
        if (current) {
          setSpeech({ labels: body.messages, language: body.language });
          setRefusal(null);
        }
      },
      (error: unknown) => {
        if (current) {
          setRefusal(refusalOf(error));
        }
      }
    );
    return () => {
      current = false;
    };
  }, [api, wanted]);

  return { ...speech, refusal };
}

function refusalOf(error: unknown): Refusal {
  if (error instanceof FoundryRefusal) {
    return { message: error.message, reason: error.reason, parameters: error.parameters };
  }
  return { message: error instanceof Error ? error.message : String(error) };
}

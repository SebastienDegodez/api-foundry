// The guides of the API whose page is open, read beside it so that a page without guide shows no tab « Guides ». A failure is
// not told: the rest of the page stays, without the tab. An answer is dropped once another API is open.
import { useEffect, useState } from 'react';
import type { ApiGuides } from '../../../shared/kernel/foundry';
import { readGuides } from '../../application/guides';
import type { GuidesGateway } from '../../application/GuidesGateway';

// The name is none while no page of an API is open.
export function useApiGuides(api: GuidesGateway, name: string | null): ApiGuides | null {
  const [read, setRead] = useState<{ name: string; guides: ApiGuides | null } | null>(null);

  useEffect(() => {
    let open = true;
    setRead(null);
    if (name !== null) {
      readGuides(api, name).then(guides => {
        if (open) {
          setRead({ name, guides });
        }
      }, () => undefined);
    }
    return () => {
      open = false;
    };
  }, [api, name]);

  return read?.name === name ? read?.guides ?? null : null;
}

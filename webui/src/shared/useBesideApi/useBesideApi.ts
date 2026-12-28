// What the page of an API reads beside it to know whether it shows a tab (its guides, the card of its agent). A failure is not told: the
// rest of the page stays, without the tab. An answer is dropped once another API is open. `read` is a function of a module, never a new one.
import { useEffect, useState } from 'react';

// The name is none while no page of an API is open.
export function useBesideApi<Gateway, Read>(read: (gateway: Gateway, name: string) => Promise<Read | null>, api: Gateway, name: string | null): Read | null {
  const [kept, setKept] = useState<{ name: string; read: Read | null } | null>(null);

  useEffect(() => {
    let open = true;
    setKept(null);
    if (name !== null) {
      read(api, name).then(answer => {
        if (open) {
          setKept({ name, read: answer });
        }
      }, () => undefined);
    }
    return () => {
      open = false;
    };
  }, [read, api, name]);

  return kept?.name === name ? kept?.read ?? null : null;
}

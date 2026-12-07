import { useEffect, useState } from 'react';
import type { FoundryApi } from '../shared/infrastructure/FoundryApi';
import type { Repository } from '../shared/kernel/foundry';
import { refusalOf, type Refusal } from '../shared/application/labels';

export type Repositories = {
  // The repositories the team space reaches, where a pull request may be opened (E1.5): null until asked, none when the
  // team folder refuses.
  repositories: Repository[] | null;
  // Why they could not be read, shown instead of « no repository ».
  refused: Refusal | null;
};

// The repositories behind the Review's « Open PR » and the Preview, read once a proposal is shown (E5.3, §11); an answer
// that arrives after the proposal or the API changed is dropped.
export function useRepositories(api: FoundryApi, wanted: boolean): Repositories {
  const [read, setRead] = useState<Repositories>({ repositories: null, refused: null });

  useEffect(() => {
    if (!wanted) {
      return;
    }
    let current = true;
    api.teamFolder().then(
      folder => current && setRead({ repositories: folder.repositories, refused: null }),
      (error: unknown) => current && setRead({ repositories: [], refused: refusalOf(error) })
    );
    return () => {
      current = false;
      setRead({ repositories: null, refused: null });
    };
  }, [api, wanted]);

  return read;
}

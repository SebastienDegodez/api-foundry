// The ViewModel of the sandbox repository in the Administration (FR-604): the git repository through which each partner company
// gets its mock, how its workflow stands, the pull request a person merges, and the declaration of another one. Offered to an
// administrator only: a person Foundry refuses to read it sees nothing of the zone. Foundry decides whether it can use a
// repository; a refusal, which names each right missing, is written under the field, which stays filled.
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import type { DeclaredSandbox, SandboxRepository } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { AdminGateway } from '../../application/AdminGateway';
import { sandboxLine, type SandboxLine } from '../../application/admin';

export type SandboxRepositoryViewModelInput = { api: AdminGateway; labels: Labels };

export type SandboxRepositoryViewModel = {
  label: Label;
  // The repository in force; none before the first declaration.
  declared: SandboxLine | null;
  // What is written in its place: none declared, or the last declaration no longer readable.
  none: string;
  repository: string;
  typeRepository: (repository: string) => void;
  // « Déclarer le dépôt », then « Déclarer un autre dépôt ».
  action: string;
  declarable: boolean;
  // What a screen reader hears once a repository is declared; empty before.
  done: string;
  refusal: string | null;
  declare: (event: FormEvent) => void;
};

export function useSandboxRepositoryViewModel({ api, labels }: SandboxRepositoryViewModelInput): SandboxRepositoryViewModel | null {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [read, setRead] = useState<SandboxRepository | null>(null);
  const [repository, setRepository] = useState('');
  const [declaring, setDeclaring] = useState(false);
  const [declared, setDeclared] = useState<DeclaredSandbox | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The zone of one API: a new API, or the end of the screen, closes it.
  const scope = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    setRead(null);
    api.sandboxRepository().then(answer => mine === scope.current && setRead(answer), () => undefined);
    return () => {
      scope.current++;
    };
  }, [api]);

  if (!read) {
    return null;
  }
  const declare = (event: FormEvent) => {
    event.preventDefault();
    const mine = scope.current;
    setDeclaring(true);
    setRefusal(null);
    setDeclared(null);
    api.declareSandboxRepository(repository.trim()).then(answer => {
      if (mine === scope.current) {
        setRead(answer);
        setDeclared(answer.repository);
        setRepository('');
        setDeclaring(false);
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        setRefusal(refusalOf(error));
        setDeclaring(false);
      }
    });
  };
  return {
    label,
    declared: read.repository && sandboxLine(label, read.repository),
    none: label(read.unreadable ? 'ui.admin.sandbox.unreadable' : 'ui.admin.sandbox.none'),
    repository,
    typeRepository: setRepository,
    action: label(read.repository ? 'ui.admin.sandbox.replace' : 'ui.admin.sandbox.declare'),
    declarable: !declaring && repository.trim() !== '',
    done: declared ? label('ui.admin.sandbox.done', declared.name) : '',
    refusal: refusal && refusalText(labels, refusal),
    declare
  };
}

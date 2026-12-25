import type { JoinableSpaces } from '../../shared/kernel/foundry';

// What the page « Rejoindre un espace » asks of Foundry, and nothing more: app/ hands it the HTTP adapter. Each one answers
// the spaces as they now are.
export interface JoiningGateway {
  joinableSpaces(): Promise<JoinableSpaces>;
  askToJoin(space: string): Promise<JoinableSpaces>;
  withdrawJoinRequest(id: string): Promise<JoinableSpaces>;
}

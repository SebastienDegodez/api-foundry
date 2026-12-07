import type { AiEngines, Algorithms, AuditRules, DictionaryProposals, OpenedPullRequest, PullRequestTarget, TeamFolder, TeamFolderChange, TeamFolderEdit, TeamMemory, TeamSkills } from '../../shared/kernel/foundry';

// What the Context screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface ContextGateway {
  teamFolder(): Promise<TeamFolder>;
  algorithms(): Promise<Algorithms>;
  auditRules(): Promise<AuditRules>;
  aiEngines(): Promise<AiEngines>;
  teamMemory(): Promise<TeamMemory>;
  // Discards a learned value for good; answers the memory as it now reads.
  discardLearnedValue(field: string, value: string): Promise<TeamMemory>;
  dictionaryProposals(): Promise<DictionaryProposals>;
  discardObservedValue(field: string, value: string): Promise<DictionaryProposals>;
  teamSkills(): Promise<TeamSkills>;
  // The pull request a change of the team folder would open; nothing is written.
  previewTeamFolderChange(edit: TeamFolderEdit): Promise<TeamFolderChange>;
  // Opens that pull request onto the repository and base branch given.
  openTeamFolderChange(edit: TeamFolderEdit, target: PullRequestTarget): Promise<OpenedPullRequest>;
}

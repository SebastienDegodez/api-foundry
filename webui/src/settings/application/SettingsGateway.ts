import type { DivergenceFollowUps, MicrocksConnection, OpenedPullRequest, PullRequestTarget, SettingsChange, SpaceSettings, TeamFolder, TeamFolderChange } from '../../shared/kernel/foundry';

// What the Settings screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface SettingsGateway {
  teamFolder(): Promise<TeamFolder>;
  spaceSettings(): Promise<SpaceSettings>;
  // Asked on its own: an unreachable Microcks is a state, never a refusal.
  microcksConnection(): Promise<MicrocksConnection>;
  divergenceFollowUps(): Promise<DivergenceFollowUps>;
  // The pull request on .foundry/config.yaml the changed settings would open; nothing is written.
  previewSpaceSettings(change: SettingsChange): Promise<TeamFolderChange>;
  openSpaceSettings(change: SettingsChange, target: PullRequestTarget): Promise<OpenedPullRequest>;
}

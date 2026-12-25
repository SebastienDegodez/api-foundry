import type { TeamSettings } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';

export type TeamSpaceLineProps = {
  settings: TeamSettings | null;
  // The team space as it is written, its name with its identifier.
  teamSpace: string | undefined;
  label: Label;
};

// The settings of the team space under the top bar: its name, its seed and its examples mode, once read.
export const TeamSpaceLine = ({ settings, teamSpace, label }: TeamSpaceLineProps) => (
  <p id="team-space" className="team-space" role="status">
    {settings ? label('ui.teamSpace.settings', teamSpace, settings.seed ?? '—', label(`ui.examplesMode.${settings.examples}`)) : null}
  </p>
);

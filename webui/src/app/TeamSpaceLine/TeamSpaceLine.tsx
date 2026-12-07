import type { TeamSettings } from '../../shared/application/FoundryApi';
import type { Label } from '../../shared/application/labels';

export type TeamSpaceLineProps = {
  settings: TeamSettings | null;
  label: Label;
};

// The settings of the team space under the top bar: its name, its seed and its examples mode, once read.
export const TeamSpaceLine = ({ settings, label }: TeamSpaceLineProps) => (
  <p id="team-space" className="team-space" role="status">
    {settings ? label('ui.teamSpace.settings', settings.teamSpace, settings.seed ?? '—', label(`ui.examplesMode.${settings.examples}`)) : null}
  </p>
);

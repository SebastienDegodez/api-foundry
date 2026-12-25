import type { Label } from '../../shared/kernel/labels';

export type JoinSpaceButtonProps = { label: Label; current: boolean; onJoin: () => void };

// « Rejoindre un espace » (A2.10), beside the team space the person works in.
export const JoinSpaceButton = ({ label, current, onJoin }: JoinSpaceButtonProps) => (
  <button type="button" className="secondary small" aria-current={current ? 'page' : undefined} onClick={onJoin}>{label('ui.tab.join')}</button>
);

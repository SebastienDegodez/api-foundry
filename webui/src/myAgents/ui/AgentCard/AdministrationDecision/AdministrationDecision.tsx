import type { AgentCardProps } from '../AgentCard';

// What the person decides of what the agent administers: to take it back, to open the form that gives something, or nothing when they administer nothing themselves.
export const AdministrationDecision = ({ viewModel: { label, changing, administration }, row, form }: AgentCardProps & { form: string }) => {
  if (row.administers) {
    return (
      <button type="button" className="secondary small" aria-disabled={changing} aria-label={row.withdrawAdministration}
        onClick={() => administration.withdraw(row)}>{label('ui.myAgents.withdraw')}</button>
    );
  }
  if (!administration.mayGive(row)) {
    return administration.known ? label('ui.myAgents.administration.none') : null;
  }
  const open = administration.openOf === row.id;
  return (
    <button type="button" className="secondary small" aria-expanded={open} aria-controls={open ? form : undefined}
      aria-label={row.giveAdministration} onClick={() => administration.toggle(row)}>{label('ui.myAgents.give')}</button>
  );
};

import type { FollowUpViewModel } from '../useFollowUpViewModel';

export type MicrocksTestProps = { proposal: NonNullable<FollowUpViewModel['proposal']> };

// The Microcks test proposed for the operation: Foundry runs nothing, the link opens it in Microcks.
export const MicrocksTest = ({ proposal }: MicrocksTestProps) => (
  <section id="microcks-test" className="microcks-test" aria-labelledby="microcks-test-title">
    <h4 id="microcks-test-title">{proposal.heading}</h4>
    <p className="chips"><span className="chip">{proposal.service}</span></p>
    <p>
      {proposal.link.href ? (
        <a href={proposal.link.href} target="_blank" rel="noopener noreferrer">{proposal.link.text}</a>
      ) : (
        proposal.link.text
      )}
    </p>
    <p className="hint">{proposal.unchanged}</p>
  </section>
);

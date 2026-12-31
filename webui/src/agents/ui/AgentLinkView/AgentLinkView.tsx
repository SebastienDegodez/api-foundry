import type { AgentLinkViewModel } from '../useAgentLinkViewModel/useAgentLinkViewModel';

// What « Connecter un agent » opens in the top bar: what to copy, what was copied, then the way to what the agent can do; for a
// person of no team, why there is nothing to copy and where to join one.
export const AgentLinkView = ({ viewModel: { label, outside, parts, copied, onCopy, onJoin, onMore } }: { viewModel: AgentLinkViewModel }) => (
  <div className="agent-link">
    {outside ? (
      <>
        <p>{label('ui.agents.link.noTeam')}</p>
        <button type="button" className="entry" onClick={onJoin}>{label('ui.top.join')}</button>
      </>
    ) : (
      <>
        <p>{label(parts?.length === 0 ? 'ui.agents.unpublished' : 'ui.agents.link.lead')}</p>
        {parts?.map(shown => (
          <div key={shown.part} className="copied-part" role="group" aria-labelledby={`agent-link-${shown.part}`}>
            <span id={`agent-link-${shown.part}`} className="part-name">{label(`ui.agents.link.${shown.part}`)}</span>
            <code>{shown.text}</code>
            <button type="button" className="secondary" aria-label={label(`ui.agents.link.${shown.part}.copy`)} onClick={() => onCopy(shown)}>{label('ui.agents.copy')}</button>
          </div>
        ))}
        <p className="done" role="status">{copied ? label(`ui.agents.link.${copied}.copied`) : null}</p>
        <button type="button" className="entry" onClick={onMore}>{label('ui.agents.link.more')}</button>
      </>
    )}
  </div>
);

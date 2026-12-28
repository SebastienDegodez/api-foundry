// The tab « Agent » of the page of an API: who the agent is and what it does, then what it can do, where to reach it and how to prove who
// one is. The owner team alone reads, above it, what to correct in a card that is not published. The addresses are texts, never links: a
// team wrote them, and an agent answers there, not a page.
import type { AgentCardViewModel } from '../useAgentCardViewModel/useAgentCardViewModel';
import './AgentCardView.css';

export const AgentCardView = ({ viewModel: { label, card, refused } }: { viewModel: AgentCardViewModel }) => (
  <div id="agent-card">
    {refused ? (
      <section className="refused" aria-labelledby="agent-card-refused">
        <h3 id="agent-card-refused">{refused.title}</h3>
        <p>{refused.consequence}</p>
        <ul>
          {refused.lines.map(line => <li key={line}>{line}</li>)}
        </ul>
      </section>
    ) : null}
    {card ? (
      <article aria-label={card.name}>
        <h3>{card.name} <span className="version">{card.version}</span></h3>
        <p className="description">{card.description}</p>
        <p className="origin">{card.origin}</p>
        <h4 id="agent-card-skills">{label('ui.agent.skills')}</h4>
        <ul className="skills" aria-labelledby="agent-card-skills">
          {card.skills.map(skill => (
            <li key={skill.id}>
              <strong>{skill.name}</strong> <code>{skill.id}</code>
              <p>{skill.description}</p>
              <p className="tags">{label('ui.agent.tags', skill.tags.join(', '))}</p>
            </li>
          ))}
        </ul>
        <h4 id="agent-card-addresses">{label('ui.agent.addresses')}</h4>
        <ul aria-labelledby="agent-card-addresses">
          {card.addresses.map(address => (
            <li key={`${address.protocol} ${address.protocolVersion} ${address.url}`}><code>{address.url}</code> <span className="protocol">{label('ui.agent.protocol', address.protocol, address.protocolVersion)}</span></li>
          ))}
        </ul>
        <h4 id="agent-card-authentication">{label('ui.agent.authentication')}</h4>
        {card.authentication.length === 0 ? <p>{label('ui.agent.authentication.none')}</p> : (
          <ul aria-labelledby="agent-card-authentication">
            {card.authentication.map(scheme => <li key={scheme.name}><code>{scheme.name}</code> {scheme.text}</li>)}
          </ul>
        )}
      </article>
    ) : null}
  </div>
);

import { AccessLine } from '../../../shared/AccessLine/AccessLine';
import { FieldTable } from '../../../shared/FieldTable/FieldTable';
import { MessageContent } from '../MessageContent/MessageContent';
import { MessageExamples } from '../MessageExamples/MessageExamples';
import { MockListening } from '../MockListening/MockListening';
import type { ChannelViewModel } from '../useChannelViewModel/useChannelViewModel';
import './ChannelPanel.css';

// The channel of an operation of an Events API: what it announces and whether the API sends or receives, the parameters of its
// address, the message chosen among its own, its headers apart from its content, its examples, where to listen to the mock,
// then where and how to connect. The examples and the mock stay beside a contract Foundry could not read: Microcks holds them.
export const ChannelPanel = ({ vm }: { vm: ChannelViewModel }) => {
  const { label, channel, message } = vm;
  if (!channel) {
    return null;
  }
  const mock = channel.mock ? <>{channel.mock.known ? <MessageExamples vm={vm} /> : null}<MockListening vm={vm} /></> : null;
  if (channel.note) {
    const note = <p className="empty" role="status">{channel.note}</p>;
    return mock ? <article className="operation channel">{note}{mock}</article> : note;
  }
  return (
    <article className="operation channel">
      {channel.description ? <p className="description">{channel.description}</p> : null}
      <dl className="facts">
        {channel.facts.map(fact => <div key={fact.term}><dt>{fact.term}</dt><dd>{fact.detail}</dd></div>)}
      </dl>
      {channel.parameters.length > 0 ? (
        <section className="card" aria-labelledby="channel-parameters">
          <h4 id="channel-parameters">{label('ui.channels.parameters')}</h4>
          <FieldTable label={label} name={label('ui.channels.parameters')} rows={channel.parameters} />
        </section>
      ) : null}
      <section className="card" aria-labelledby="channel-messages">
        <h4 id="channel-messages">{label(channel.messages.length > 1 ? 'ui.channels.messages' : 'ui.channels.message')}</h4>
        {channel.messages.length > 1 ? (
          <fieldset className="choice">
            <legend>{label('ui.channels.message.choose')}</legend>
            {channel.messages.map(one => (
              <label key={one.key}>
                <input type="radio" name="channel-message" checked={one.key === message?.key} onChange={() => vm.chooseMessage(one.key)} />
                <span>{one.name}</span>
              </label>
            ))}
          </fieldset>
        ) : null}
        {message ? (
          <>
            <p className="message-name"><code>{message.name}</code>{message.contentType ? <span className="content-type">{message.contentType}</span> : null}</p>
            {message.title ? <p className="message-title">{message.title}</p> : null}
            {message.description ? <p className="message-text">{message.description}</p> : null}
            <MessageContent label={label} title={label('ui.channels.content')} content={message.payload} />
            {message.headers ? <MessageContent label={label} title={label('ui.channels.headers')} content={message.headers} /> : null}
          </>
        ) : <p className="empty">{channel.messagesNote}</p>}
      </section>
      {mock}
      <section className="card" aria-labelledby="channel-servers">
        <h4 id="channel-servers">{label('ui.channels.servers')}</h4>
        {channel.servers.length > 0 ? (
          <ul className="servers" aria-labelledby="channel-servers">
            {channel.servers.map(server => (
              <li key={server.name}>
                {server.note ? <><p className="server"><strong>{server.name}</strong></p><p className="server-text">{server.note}</p></> : (
                  <>
                    <p className="server"><strong>{server.name}</strong><code>{server.address}</code><span className="protocol">{server.protocol}</span></p>
                    {server.description ? <p className="server-text">{server.description}</p> : null}
                    <AccessLine label={label} access={server.access} />
                  </>
                )}
              </li>
            ))}
          </ul>
        ) : null}
        {channel.serversNote ? <p className="empty">{channel.serversNote}</p> : null}
      </section>
    </article>
  );
};

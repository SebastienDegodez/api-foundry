import { CopyCommand } from '../../../shared/CopyCommand/CopyCommand';
import type { ChannelViewModel } from '../useChannelViewModel/useChannelViewModel';
import './MockListening.css';

type MockListeningProps = { vm: Pick<ChannelViewModel, 'label' | 'channel' | 'microcksUrl' | 'copy' | 'copied'> };

// Where to listen to the messages Microcks sends, a block a protocol, each value with its own button and one button for all of
// them, and what Microcks does not tell; why it sends none otherwise. Then the way to Microcks.
export const MockListening = ({ vm }: MockListeningProps) => {
  const { label, channel, microcksUrl } = vm;
  if (!channel?.mock) {
    return null;
  }
  return (
    <section className="card mock-listening" aria-labelledby="channel-mock">
      <h4 id="channel-mock">{label('ui.channels.mock')}</h4>
      <p className="mock-standing">{channel.mock.standing}</p>
      {channel.mock.targets.map(target => (
        <section key={target.key} className="target" aria-labelledby={`mock-${target.key}`}>
          <h5 id={`mock-${target.key}`}>{target.protocol}</h5>
          {target.notes.map(note => <p key={note} className="untold">{note}</p>)}
          {target.lines.map((line, index) => (
            <CopyCommand key={line.key} command={line.value} copyLabel={label('ui.operations.copy')} onCopy={vm.copy} namedBy={`mock-${target.key}-${index}`}>
              <span id={`mock-${target.key}-${index}`} className="term">{line.term}</span>
            </CopyCommand>
          ))}
          <button type="button" className="secondary small copy-all" aria-describedby={`mock-${target.key}`} onClick={() => vm.copy(target.all)}>{label('ui.channels.mock.copyAll')}</button>
        </section>
      ))}
      {channel.mock.destinationsLeftOut ? <p className="left-out">{channel.mock.destinationsLeftOut}</p> : null}
      {channel.mock.targets.length > 0 ? <p className="copied" role="status">{vm.copied ? label('ui.channels.mock.copied') : ''}</p> : null}
      {microcksUrl ? <a className="secondary small microcks" href={microcksUrl} target="_blank" rel="noopener noreferrer">{label('ui.operations.openInMicrocks')}</a> : null}
    </section>
  );
};

import type { ChannelViewModel } from '../useChannelViewModel/useChannelViewModel';
import './MessageExamples.css';

type MessageExamplesProps = { vm: Pick<ChannelViewModel, 'label' | 'channel' | 'message' | 'examples' | 'example' | 'chooseExample'> };

// The examples Microcks holds of the message shown: the choice between them, whether a person reviewed the one chosen and where
// it comes from, its headers, then its content as Microcks holds it.
export const MessageExamples = ({ vm }: MessageExamplesProps) => {
  const { label, channel, example, examples } = vm;
  const several = (channel?.messages.length ?? 0) > 1;
  return (
    <section className="card message-examples" aria-labelledby="channel-examples">
      <h4 id="channel-examples">{label('ui.channels.examples')}</h4>
      {examples.length > 1 ? (
        <fieldset className="choice">
          <legend>{label('ui.channels.examples.choose')}</legend>
          {examples.map(one => (
            <label key={one.key}>
              <input type="radio" name="channel-example" checked={one.key === example?.key} onChange={() => vm.chooseExample(one.key)} />
              <span>{one.name}</span>
            </label>
          ))}
        </fieldset>
      ) : null}
      {example ? (
        <>
          <p className="example-name">
            <code>{example.name}</code>
            <span className={example.reviewed ? 'standing reviewed' : 'standing'}>{example.standing}</span>
            <span className="origin">{example.origin}</span>
          </p>
          {several && example.message === null ? <p className="unplaced">{label('ui.channels.examples.unplaced')}</p> : null}
          {example.headers.length > 0 ? (
            <>
              <h5 id="example-headers">{label('ui.channels.examples.headers')}</h5>
              <dl className="example-headers" aria-labelledby="example-headers">
                {example.headers.map(header => <div key={header.name}><dt>{header.name}</dt><dd>{header.value}</dd></div>)}
              </dl>
            </>
          ) : null}
          <figure aria-labelledby="example-content">
            <figcaption id="example-content">{label('ui.channels.examples.payload')}</figcaption>
            <pre><code>{example.content}</code></pre>
          </figure>
        </>
      ) : null}
      {example || channel?.mock?.leftOut ? null : <p className="empty">{label('ui.channels.examples.none')}</p>}
      {channel?.mock?.leftOut ? <p className="left-out">{channel.mock.leftOut}</p> : null}
    </section>
  );
};

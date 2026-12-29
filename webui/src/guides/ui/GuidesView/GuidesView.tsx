// The tab « Guides » of the page of an API: on the left its guides by their title, in the order of its team, when there are several;
// beside them the one opened, who wrote it and that nothing verified it said before its text. The owner team alone reads, above them,
// that the other teams do not read them, when a private API shares their folder, and which guides are not shown and why.
import { GuideText } from '../GuideText/GuideText';
import type { GuidesViewModel } from '../useGuidesViewModel/useGuidesViewModel';
import './GuidesView.css';

export const GuidesView = ({ viewModel: vm }: { viewModel: GuidesViewModel }) => {
  const { label, guide } = vm;
  return (
    <div id="guides">
      {vm.sharedWithPrivate ? (
        <section className="told" aria-labelledby="guides-shared-with-private">
          <h3 id="guides-shared-with-private">{label('ui.guides.sharedWithPrivate')}</h3>
          <p>{label('ui.guides.sharedWithPrivate.why')}</p>
        </section>
      ) : null}
      {vm.leftOut.length === 0 ? null : (
        <section className="told" aria-labelledby="guides-left-out">
          <h3 id="guides-left-out">{label('ui.guides.leftOut')}</h3>
          {vm.leftOut.map(line => <p key={line}>{line}</p>)}
        </section>
      )}
      <div className={vm.entries.length > 1 ? 'listed' : undefined}>
        {vm.entries.length > 1 ? (
          <nav aria-label={vm.listed}>
            <ul>
              {vm.entries.map(entry => (
                <li key={entry.name}>
                  <button type="button" aria-current={entry.opened ? 'page' : undefined} onClick={() => vm.open(entry.name)}>{entry.title}</button>
                </li>
              ))}
            </ul>
          </nav>
        ) : null}
        {guide ? (
          <article aria-label={guide.title} aria-busy={guide.text === null && !guide.failed}>
            <p className="origin">{guide.origin}{guide.changed ? <>{' '}<span className="changed">{guide.changed}</span></> : null}</p>
            {guide.failed ? (
              <p className="reading"><span>{label('ui.guides.unread')}</span> <button type="button" className="secondary small" onClick={() => vm.open(guide.name)}>{label('ui.guides.retry')}</button></p>
            ) : null}
            {guide.text === null && !guide.failed ? <p className="reading">{label('ui.guides.reading')}</p> : null}
            {guide.text === null ? null : <GuideText key={guide.name} text={guide.text} label={label} />}
          </article>
        ) : null}
      </div>
    </div>
  );
};

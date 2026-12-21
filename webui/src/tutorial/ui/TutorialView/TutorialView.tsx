import { useEffect, useRef } from 'react';
import { useAnchors, type Rect } from '../useAnchors/useAnchors';
import { useStepTarget } from '../useStepTarget/useStepTarget';
import type { TutorialViewModel } from '../useTutorialViewModel/useTutorialViewModel';

export type TutorialViewProps = { viewModel: TutorialViewModel };

const MARGIN = 24;
// Around the element, the part left sharp.
const ROOM = 8;
const PANEL_WIDTH = 560;
// Under this free height beside the element, the panel goes above or below it.
const PANEL_MIN_HEIGHT = 460;
const MARK_HEIGHT = 26;

type Place = { top: string; bottom: string; left: string; right: string; maxHeight: string };

const px = (value: number) => `${value}px`;

// The panel where the text has room: beside the element, else under or above it when the text fits there, else in the
// bottom corner away from the element framed, over the block, which then fills the screen; centred in the page when the step points at no
// element. Every side is set, so the centring of the sheet never applies to a placed panel.
export function panelPlace(anchor: Rect | undefined, width: number, height: number, focus: Rect = anchor ?? { top: 0, left: 0, width: 0, height: 0 }): Place | undefined {
  if (!anchor) {
    return undefined;
  }
  const right = anchor.left + anchor.width;
  const bottom = anchor.top + anchor.height;
  const top = Math.max(MARGIN, Math.min(anchor.top, height - PANEL_MIN_HEIGHT - MARGIN));
  const beside = { top: px(top), bottom: 'auto', right: 'auto', maxHeight: px(height - top - MARGIN) };
  if (width - right - 2 * MARGIN >= PANEL_WIDTH) {
    return { ...beside, left: px(right + MARGIN) };
  }
  if (anchor.left - 2 * MARGIN >= PANEL_WIDTH) {
    return { ...beside, left: px(anchor.left - MARGIN - PANEL_WIDTH) };
  }
  const left = px(Math.max(MARGIN, Math.min(anchor.left, width - PANEL_WIDTH - MARGIN)));
  const below = height - bottom - 2 * MARGIN;
  const above = anchor.top - 2 * MARGIN;
  if (below >= PANEL_MIN_HEIGHT && below >= above) {
    return { top: px(bottom + MARGIN), bottom: 'auto', left, right: 'auto', maxHeight: px(below) };
  }
  if (above >= PANEL_MIN_HEIGHT) {
    return { top: 'auto', bottom: px(height - anchor.top + MARGIN), left, right: 'auto', maxHeight: px(above) };
  }
  // In the corner away from the element framed, so it stays in view.
  const onRight = focus.left + focus.width / 2 > width / 2;
  return { top: 'auto', bottom: px(MARGIN), left: onRight ? px(MARGIN) : 'auto', right: onRight ? 'auto' : px(MARGIN), maxHeight: px(height - 2 * MARGIN) };
}

// The four blurred panes around the element: the element itself, and nothing else, stays sharp and usable.
function panes(anchor: Rect) {
  const top = anchor.top - ROOM;
  const bottom = anchor.top + anchor.height + ROOM;
  const left = anchor.left - ROOM;
  const right = anchor.left + anchor.width + ROOM;
  return [
    { key: 'top', top: 0, left: 0, width: '100vw', height: `${Math.max(0, top)}px` },
    { key: 'bottom', top: `${bottom}px`, left: 0, width: '100vw', height: `calc(100vh - ${bottom}px)` },
    { key: 'left', top: `${top}px`, left: 0, width: `${Math.max(0, left)}px`, height: `${bottom - top}px` },
    { key: 'right', top: `${top}px`, left: `${right}px`, width: `calc(100vw - ${right}px)`, height: `${bottom - top}px` }
  ];
}

// The tutorial over the real screen: the page blurred around the block of the step, which stays sharp and usable (the
// whole page veiled lightly on a step about the screen), the element to look at or to use framed in that block, and a
// large panel that tells a newcomer what the zone is for. On the tour of a page, each zone's number floats over the blur
// and leads straight to it, as does the row of numbers in the panel, which stays reachable when the panel covers a
// number and is the one a keyboard or a screen reader uses. The heading takes the focus at each step, so a screen
// reader reads it; Escape closes the tutorial wherever the focus is.
export const TutorialView = ({ viewModel: vm }: TutorialViewProps) => {
  const panel = useRef<HTMLElement>(null);
  const heading = useRef<HTMLHeadingElement>(null);
  const targets = [...new Set([...(vm.target ? [vm.target] : []), ...vm.marks.map(mark => mark.target)])];
  const anchors = useAnchors(panel, targets);
  const anchor = vm.target ? anchors[vm.target] : undefined;
  useStepTarget(panel, vm.target, vm.action, vm.onNext, vm.reveal);
  useEffect(() => {
    heading.current?.focus({ preventScroll: true });
  }, [vm.title]);
  const { onClose } = vm;
  useEffect(() => {
    const close = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !event.defaultPrevented) onClose();
    };
    document.addEventListener('keydown', close);
    return () => document.removeEventListener('keydown', close);
  }, [onClose]);
  return (
    <>
      {anchor ? null : <div className="tutorial-blur whole" aria-hidden="true" />}
      {anchor ? (
        <>
          {panes(anchor).map(({ key, ...place }) => <div key={key} className="tutorial-blur" aria-hidden="true" style={place} />)}
          <div className={`tutorial-halo${vm.action ? ' act' : ''}`} aria-hidden="true"
            style={{ top: `${anchor.focus.top - ROOM}px`, left: `${anchor.focus.left - ROOM}px`, width: `${anchor.focus.width + 2 * ROOM}px`, height: `${anchor.focus.height + 2 * ROOM}px` }} />
        </>
      ) : null}
      {vm.marks.map(mark => {
        const at = anchors[mark.target];
        return at ? (
          <button key={mark.target} type="button" className={`tutorial-mark${mark.current ? ' current' : ''}`}
            aria-hidden="true" tabIndex={-1} title={mark.title} onClick={() => vm.onJump(mark.index)}
            style={{ top: `${Math.max(0, at.top - ROOM - MARK_HEIGHT / 2)}px`, left: `${Math.max(0, at.left - ROOM - MARK_HEIGHT / 2)}px` }}>
            {mark.number}
          </button>
        ) : null;
      })}
      <section ref={panel} className={`tutorial${anchor ? ' anchored' : ''}`} role="dialog" aria-modal="false" aria-labelledby="tutorial-title"
        style={panelPlace(anchor, window.innerWidth, window.innerHeight, anchor?.focus)}>
        <p className="position"><span>{vm.tourTitle}</span><span>{vm.position}</span></p>
        <h2 id="tutorial-title" ref={heading} tabIndex={-1}>{vm.title}</h2>
        <p className="text">{vm.text}</p>
        {vm.marks.length ? (
          <nav className="zones" aria-label={vm.label('ui.tutorial.zones')}>
            {vm.marks.map(mark => (
              <button key={mark.target} type="button" className={mark.current ? 'current' : undefined} title={mark.title}
                aria-label={`${mark.number} ${mark.title}`} aria-current={mark.current ? 'step' : undefined} onClick={() => vm.onJump(mark.index)}>
                {mark.number}
              </button>
            ))}
          </nav>
        ) : null}
        {vm.yourTurn ? <p className="act">{vm.yourTurn}</p> : null}
        {vm.hint ? (
          <p className="hint">{vm.hint}{vm.elsewhere ? (
            <> <button type="button" className="secondary small" onClick={vm.onShow}>{vm.label('ui.tutorial.show')}</button></>
          ) : null}</p>
        ) : null}
        <div className="actions">
          <button type="button" className="secondary" onClick={vm.onClose}>{vm.label('ui.tutorial.close')}</button>
          <button type="button" className="secondary" disabled={vm.first} onClick={vm.onPrevious}>{vm.label('ui.tutorial.previous')}</button>
          <button type="button" className="primary" onClick={vm.onPrimary}>{vm.primary}</button>
        </div>
      </section>
    </>
  );
};

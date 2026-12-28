import { useEffect, useRef, useState } from 'react';
import type { Label } from '../kernel/labels';
import './FoldedText.css';

// A text of the contract, shown as written, folded after three lines when it is longer, until the person asks for the rest.
export const FoldedText = ({ label, text }: { label: Label; text: string }) => {
  const shown = useRef<HTMLParagraphElement>(null);
  const [folded, setFolded] = useState(true);
  const [longer, setLonger] = useState(false);
  useEffect(() => {
    const paragraph = shown.current;
    if (!paragraph || !folded) {
      return;
    }
    const measure = () => setLonger(paragraph.scrollHeight > paragraph.clientHeight + 1);
    measure();
    if (typeof ResizeObserver === 'undefined') {
      return;
    }
    // Its width changes with the window, and it has no height while the response that holds it is closed.
    const resized = new ResizeObserver(measure);
    resized.observe(paragraph);
    return () => resized.disconnect();
  }, [text, folded]);
  return (
    <div className="folded-text">
      <p ref={shown} className={folded ? 'folded' : undefined}>{text}</p>
      {longer ? (
        <button type="button" aria-expanded={!folded} onClick={() => setFolded(!folded)}>
          {label(folded ? 'ui.operations.meaning.more' : 'ui.operations.meaning.less')}
        </button>
      ) : null}
    </div>
  );
};

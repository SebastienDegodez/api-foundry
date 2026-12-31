import type { CopiedText } from '../../application/graphQlMock';

export type CallTextProps = { text: CopiedText; copied: string; copy: (text: CopiedText) => void };

// A text of a call under its title, with its own button, and what is said once it is copied.
export const CallText = ({ text, copied, copy }: CallTextProps) => (
  <figure aria-labelledby={`graphql-call-${text.key}`}>
    <figcaption>
      <span id={`graphql-call-${text.key}`}>{text.title}</span>
      <span className="copied" role="status">{copied}</span>
      <button type="button" className="secondary small" onClick={() => copy(text)}>{text.copy}</button>
    </figcaption>
    <pre><code>{text.text}</code></pre>
  </figure>
);

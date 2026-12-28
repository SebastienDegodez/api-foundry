// A command to copy apart from the call of the page (P5.3, P5.4): its title, what it gives, the command and its own button, which says once it
// is copied.
export type CliCommandProps = { id: string; title: string; text: string; command: string; copy: string; copied: string | null; onCopy: () => void };

export const CliCommand = ({ id, title, text, command, copy, copied, onCopy }: CliCommandProps) => (
  <section className="apart" aria-labelledby={id}>
    <h3 id={id}>{title}</h3>
    <p className="gives">{text}</p>
    <div className="terminal">
      <header>
        <p className="command"><span aria-hidden="true">$ </span><code>{command}</code></p>
        <button type="button" className="secondary small" onClick={onCopy}>{copy}</button>
      </header>
    </div>
    <p className="copied" role="status">{copied ?? ''}</p>
  </section>
);

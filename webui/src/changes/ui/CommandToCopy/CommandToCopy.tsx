// A command of the panel « Migrer depuis votre poste », its button and, right under them, what the button did (FR-505).
export type CommandToCopyProps = {
  command: string;
  // The name of the button, and what is announced once it copied; empty until then.
  copy: string;
  copied: string;
  onCopy: () => void;
};

export const CommandToCopy = ({ command, copy, copied, onCopy }: CommandToCopyProps) => (
  <div className="command">
    <p><span aria-hidden="true">$ </span><code>{command}</code></p>
    <button type="button" className="secondary small" onClick={onCopy}>{copy}</button>
    <p className="copied" role="status">{copied}</p>
  </div>
);

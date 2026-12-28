// What is said of a language beside its name: « Préversion chez Kiota » when Kiota says so, then « Éprouvé par Foundry » or
// « Pas encore éprouvé par Foundry ».
import type { LanguageMentions as Mentions } from '../kernel/clientCommands';
import './LanguageMentions.css';

export const LanguageMentions = ({ mentions }: { mentions: Mentions }) => (
  <p className="language-mentions">
    {mentions.maturity ? <><span className="maturity">{mentions.maturity}</span>{' '}</> : null}
    <span className={mentions.proved ? 'proved' : undefined}>{mentions.proof}</span>
  </p>
);

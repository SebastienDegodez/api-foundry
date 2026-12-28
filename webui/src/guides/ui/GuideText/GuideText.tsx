// The text of a guide: laid out, or as its team wrote it when laying it out would cost too much or fails, so that a guide never takes
// the page of the API down with it. A boundary of errors is the one thing React asks a class for.
import { Component, type ReactNode } from 'react';
import type { Label } from '../../../shared/kernel/labels';
import { isLaidOut } from '../../application/guides';
import { GuideMarkdown } from '../GuideMarkdown/GuideMarkdown';
import './GuideText.css';

type GuideTextProps = { text: string; label: Label };

export class GuideText extends Component<GuideTextProps, { failed: boolean }> {
  override state = { failed: false };

  static getDerivedStateFromError(): { failed: boolean } {
    return { failed: true };
  }

  override render(): ReactNode {
    const { text, label } = this.props;
    return this.state.failed || !isLaidOut(text) ? <pre className="guide-as-written">{text}</pre> : <GuideMarkdown text={text} label={label} />;
  }
}

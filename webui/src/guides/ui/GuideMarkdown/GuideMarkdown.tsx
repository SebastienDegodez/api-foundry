// The Markdown of a guide, laid out: headings, lists, tables and blocks of code. A team wrote it, nothing verified it: its HTML is
// shown as the text it is and never read by the browser, a link opens another site in a tab of its own and nothing else, an image
// gives its alternative text alone, so that opening a guide asks nothing of another site.
import Markdown, { type Components } from 'react-markdown';
import remarkGfm from 'remark-gfm';
import type { Label } from '../../../shared/kernel/labels';
import { GuideImage } from '../GuideImage/GuideImage';
import { GuideLink } from '../GuideLink/GuideLink';
import './GuideMarkdown.css';

const PLUGINS = [remarkGfm];

// A box of a list of tasks, read in the line as the text it marks.
const taskBox: Components['input'] = ({ checked }) => (checked ? '☑' : '☐');

// The page titles the API at the second level: the first heading of a guide comes under it.
const COMPONENTS: Components = { a: GuideLink, img: GuideImage, input: taskBox, h1: 'h3', h2: 'h4', h3: 'h5', h4: 'h6', h5: 'h6' };

export const GuideMarkdown = ({ text, label }: { text: string; label: Label }) => (
  <div className="guide-markdown">
    <Markdown remarkPlugins={PLUGINS} components={COMPONENTS} remarkRehypeOptions={{ footnoteLabel: label('ui.guides.footnotes') }}>{text}</Markdown>
  </div>
);

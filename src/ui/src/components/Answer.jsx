import { useMemo } from 'react';
import Markdown from 'react-markdown';
import remarkGfm from 'remark-gfm';
import SafeLink from './SafeLink.jsx';
import { citations, citePrefix } from './citations.js';
import styles from './Answer.module.css';

/**
 * The text of an answer. It comes from a model, so it is displayed carefully:
 * HTML in it is shown as text and never runs, and a picture is left out, because loading it would tell another website about the reader.
 */
export default function Answer({ text, sources, onCite }) {
  const plugins = useMemo(() => [remarkGfm, citations(sources.map((source) => source.number))], [sources]);

  const link = ({ href, children }) => {
    if (!href?.startsWith(citePrefix)) return <SafeLink url={href}>{children}</SafeLink>;
    const number = Number(href.slice(citePrefix.length));
    return <button type="button" className={styles.cite} aria-label={`Show source ${number}`} onClick={() => onCite(number)}>{children}</button>;
  };

  return (
    <div className={styles.answer}>
      <Markdown remarkPlugins={plugins} disallowedElements={['img']} components={{ a: link }}>{text}</Markdown>
    </div>
  );
}

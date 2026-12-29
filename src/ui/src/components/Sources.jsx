import SourceItem from './SourceItem.jsx';
import styles from './Sources.module.css';

/** Where an answer comes from. */
export default function Sources({ id, sources, title }) {
  return (
    <section aria-label={title} className={styles.sources}>
      <h3>{title}</h3>
      {sources.map((source) => <SourceItem key={source.number} messageId={id} source={source} />)}
    </section>
  );
}

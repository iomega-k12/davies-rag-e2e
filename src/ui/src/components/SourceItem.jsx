import Badge from './Badge.jsx';
import Icon from './Icon.jsx';
import SafeLink from './SafeLink.jsx';
import { sourceId } from './showSource.js';
import styles from './Sources.module.css';

const icons = { document: 'description', database: 'database', web: 'public', tool: 'build' };

/** One line for a source. It opens to the text that the answer was written from. */
export default function SourceItem({ messageId, source }) {
  const place = [source.page && `Page ${source.page}`, source.section].filter(Boolean).join(' · ');
  return (
    <details id={sourceId(messageId, source.number)} className={styles.source}>
      <summary>
        <span className={styles.number}>{source.number}</span>
        <Icon name={icons[source.kind] ?? 'description'} size={18} />
        <span className={styles.names}>
          <span className={styles.name}>{source.title}</span>
          {place && <span className={styles.place}>{place}</span>}
        </span>
        {source.kind === 'web' && <Badge kind="online" icon={null}>Online</Badge>}
        <Icon name="expand_more" size={18} />
      </summary>
      <div className={styles.content}>
        {source.url && <p><SafeLink url={source.url}>Open the website</SafeLink></p>}
        <p className={styles.text}>{source.text}</p>
        {source.sql && <details className={styles.sql}><summary>SQL written by the assistant</summary><pre>{source.sql}</pre></details>}
      </div>
    </details>
  );
}

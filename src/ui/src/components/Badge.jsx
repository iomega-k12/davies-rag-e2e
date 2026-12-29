import Icon from './Icon.jsx';
import styles from './Badge.module.css';

/** A small label. kind: "success", "failed", "online" or "quiet". */
export default function Badge({ kind = 'success', icon = 'check_circle', children }) {
  return <span className={`${styles.badge} ${styles[kind]}`}>{icon && <Icon name={icon} size={14} />}{children}</span>;
}

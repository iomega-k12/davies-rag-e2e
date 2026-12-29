import Icon from './Icon.jsx';
import styles from './Notice.module.css';

/** Something failed. The icon and the text say it too, so it never depends on the colour alone. */
export default function Notice({ title, children, icon = 'error', action, onAction }) {
  return (
    <div role="alert" className={styles.notice}>
      <Icon name={icon} />
      <div className={styles.text}>
        {title && <strong className={styles.title}>{title}</strong>}
        <span>{children}</span>
      </div>
      {action && <button type="button" className={styles.action} onClick={onAction}>{action}</button>}
    </div>
  );
}

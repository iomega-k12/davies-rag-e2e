import Icon from './Icon.jsx';
import styles from './IconButton.module.css';

/** A button with only an icon. The label is for screen readers and the tooltip. kind: "plain", "rail" or "accent". */
export default function IconButton({ icon, label, kind = 'plain', className = '', ...others }) {
  return (
    <button type="button" aria-label={label} title={label} className={`${styles.button} ${styles[kind]} ${className}`} {...others}>
      <Icon name={icon} />
    </button>
  );
}

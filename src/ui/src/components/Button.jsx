import Icon from './Icon.jsx';
import styles from './Button.module.css';

/** A button with text. kind: "primary" or "outline". */
export default function Button({ kind = 'outline', icon, children, className = '', ...others }) {
  return (
    <button type="button" className={`${styles.button} ${styles[kind]} ${className}`} {...others}>
      {icon && <Icon name={icon} size={18} />}
      {children}
    </button>
  );
}

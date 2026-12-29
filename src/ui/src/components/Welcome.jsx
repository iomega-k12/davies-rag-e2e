import Icon from './Icon.jsx';
import styles from './Welcome.module.css';

export default function Welcome() {
  return (
    <div className={styles.welcome}>
      <Icon name="waving_hand" size={28} />
      <h2>How can I help today?</h2>
      <p>Ask about insurance policies, check the weather or the local time, or save a preference. Every answer shows its sources.</p>
    </div>
  );
}

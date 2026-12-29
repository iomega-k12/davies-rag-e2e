import { formatCityTime } from '../text/dates.js';
import styles from './Cards.module.css';

export default function TimeCard({ card }) {
  return (
    <article className={`${styles.card} ${styles.row}`}>
      <div>
        <h3 className={styles.title}>{card.city}, India</h3>
        <p className={styles.small}>Local time</p>
      </div>
      <span className={styles.large}>{formatCityTime(card.localTime)}</span>
    </article>
  );
}

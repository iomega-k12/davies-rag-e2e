import SafeLink from '../components/SafeLink.jsx';
import { formatCityTime } from '../text/dates.js';
import styles from './Cards.module.css';

/** The credit is a condition of the licence of the weather data (CC BY 4.0). */
export default function WeatherCard({ card }) {
  return (
    <article className={`${styles.card} ${styles.row}`}>
      <div>
        <h3 className={styles.title}>{card.city}, India</h3>
        <p className={styles.small}>{card.condition.charAt(0).toUpperCase() + card.condition.slice(1)} · Humidity {card.humidity}% · Local time {formatCityTime(card.localTime)}</p>
        <p className={styles.small}><SafeLink url="https://open-meteo.com/">Weather data by Open-Meteo</SafeLink></p>
      </div>
      <span className={styles.large}>{card.temperature}°{card.unit}</span>
    </article>
  );
}

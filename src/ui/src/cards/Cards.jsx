import RecordsCard from './RecordsCard.jsx';
import TimeCard from './TimeCard.jsx';
import WeatherCard from './WeatherCard.jsx';
import styles from './Cards.module.css';

/** Chooses a component for each card. A saved preference needs none: its label and the text say it all. */
export default function Cards({ cards, isBusy, onSend }) {
  const shown = cards.filter((card) => card.kind !== 'preference');
  if (shown.length === 0) return null;
  return (
    <div className={styles.cards}>
      {shown.map((card, index) => {
        switch (card.kind) {
          case 'weather': return <WeatherCard key={index} card={card} />;
          case 'time': return <TimeCard key={index} card={card} />;
          case 'records': return <RecordsCard key={index} card={card} isBusy={isBusy} onSend={onSend} />;
          default: return null;
        }
      })}
    </div>
  );
}

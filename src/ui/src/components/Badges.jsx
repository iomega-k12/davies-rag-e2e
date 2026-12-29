import { recordKind } from '../cards/recordKind.js';
import Badge from './Badge.jsx';
import styles from './Badges.module.css';

const done = {
  weather: { icon: 'wb_sunny', text: 'Checked weather' },
  time: { icon: 'schedule', text: 'Checked local time' },
  preference: { icon: 'check_circle', text: 'Saved preference' },
};

/** What the assistant did for this answer. Made from the cards, because these are saved with the chat. */
export default function Badges({ reply }) {
  const all = reply.cards.map((card) => done[card.kind] ?? { icon: 'check_circle', text: `Looked up ${recordKind(card.columns)}` });
  const badges = all.filter((badge, index) => all.findIndex((other) => other.text === badge.text) === index);
  if (badges.length === 0 && !reply.fromCache) return null;
  return (
    <div className={styles.badges}>
      {badges.map((badge) => <Badge key={badge.text} icon={badge.icon}>{badge.text}</Badge>)}
      {reply.fromCache && <Badge kind="quiet" icon="bolt">From cache</Badge>}
    </div>
  );
}

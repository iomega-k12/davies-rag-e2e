import { formatTime } from '../text/dates.js';
import styles from './UserMessage.module.css';

export default function UserMessage({ message }) {
  return (
    <div className={styles.bubble}>
      <span className="sr-only">You said:</span>
      <p>{message.text}</p>
      <time dateTime={message.createdAt}>{formatTime(message.createdAt)}</time>
    </div>
  );
}

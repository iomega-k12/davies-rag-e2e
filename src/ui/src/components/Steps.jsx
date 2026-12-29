import { currentLabel, stepDetail, stepLabel } from '../text/labels.js';
import Icon from './Icon.jsx';
import styles from './Steps.module.css';

/**
 * What the assistant planned and did, above its answer. Each step appears live, with what came out of it.
 * The list stays open, also after a reload. The user can fold it.
 */
export default function Steps({ reply }) {
  const done = reply.steps.filter((step) => step.status === 'done');
  // Once the text arrives, only the last details are missing.
  const isBusy = reply.state === 'working' && !reply.text;
  if (done.length === 0 && !isBusy) return null;
  return (
    <details open className={styles.steps}>
      <summary><Icon name="expand_more" size={18} />Plan and status{done.length > 0 && ` · ${done.length} ${done.length === 1 ? 'step' : 'steps'}`}</summary>
      <ol className={styles.list}>
        {done.map((step, index) => (
          // Steps are only added at the end, so the position is a safe key.
          <li key={index}>
            <Icon name="check_circle" size={16} />
            <span>{stepLabel(step)}{step.detail && <span className={styles.detail}>{stepDetail(step)}</span>}</span>
            <span className={styles.seconds}>{step.seconds.toFixed(1)} s</span>
          </li>
        ))}
      </ol>
      {isBusy && <p role="status" className={styles.current}><span className={styles.spinner} aria-hidden="true" />{currentLabel(reply)}...</p>}
    </details>
  );
}

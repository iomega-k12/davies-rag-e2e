import { columnLabel, formatCell } from './recordKind.js';
import styles from './Cards.module.css';

/** The remaining fields of a record, each with its name. */
export default function Facts({ record }) {
  const fields = Object.entries(record);
  if (fields.length === 0) return null;
  return (
    <dl className={styles.facts}>
      {fields.map(([column, value]) => (
        <div key={column}>
          <dt>{columnLabel(column)}</dt>
          <dd>{formatCell(column, value)}</dd>
        </div>
      ))}
    </dl>
  );
}

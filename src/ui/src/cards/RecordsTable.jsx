import { columnLabel, formatCell } from './recordKind.js';
import styles from './Cards.module.css';

/** For policies, and for whatever else a query returns. It can be scrolled sideways, also with the keyboard. */
export default function RecordsTable({ columns, rows }) {
  return (
    <div className={styles.tableArea} role="region" aria-label="Records" tabIndex={0}>
      <table className={styles.table}>
        <thead><tr>{columns.map((column) => <th key={column} scope="col">{columnLabel(column)}</th>)}</tr></thead>
        <tbody>
          {rows.map((row, index) => <tr key={index}>{row.map((cell, position) => <td key={position}>{formatCell(columns[position], cell)}</td>)}</tr>)}
        </tbody>
      </table>
    </div>
  );
}

import { useState } from 'react';
import ClaimCard from './ClaimCard.jsx';
import CustomerCard from './CustomerCard.jsx';
import CustomerMatches from './CustomerMatches.jsx';
import RecordsTable from './RecordsTable.jsx';
import { recordKind, toObject } from './recordKind.js';
import styles from './Cards.module.css';

const firstRows = 5;

/** Rows from the customer database, in the form that suits them. */
export default function RecordsCard({ card, isBusy, onSend }) {
  const [showsAll, setShowsAll] = useState(false);
  const rows = showsAll ? card.rows : card.rows.slice(0, firstRows);
  const records = rows.map((row) => toObject(card.columns, row));

  const content = () => {
    switch (recordKind(card.columns)) {
      case 'claims': return records.map((claim) => <ClaimCard key={claim.ClaimNumber} claim={claim} />);
      case 'customers': return card.rows.length === 1
        ? <CustomerCard customer={records[0]} isBusy={isBusy} onSend={onSend} />
        : <CustomerMatches customers={records} isBusy={isBusy} onSend={onSend} />;
      default: return <RecordsTable columns={card.columns} rows={rows} />;
    }
  };
  return (
    <>
      {content()}
      {rows.length < card.rows.length && <button type="button" className={styles.more} onClick={() => setShowsAll(true)}>Show all {card.rows.length}</button>}
      {card.isCut && <p className={styles.small}>There are more records than these {card.rows.length}.</p>}
    </>
  );
}

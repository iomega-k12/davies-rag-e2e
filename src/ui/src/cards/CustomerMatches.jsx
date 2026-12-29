import styles from './Cards.module.css';

/** Several customers fit. Clicking one asks for its details. */
export default function CustomerMatches({ customers, isBusy, onSend }) {
  return (
    <div className={styles.grid}>
      {customers.map((customer) => (
        <button
          key={customer.CustomerNumber} type="button" disabled={isBusy} className={`${styles.card} ${styles.choice}`}
          onClick={() => onSend(`Show the contact details of customer ${customer.CustomerNumber}`)}
        >
          <span className={styles.title}>{customer.FullName}</span>
          <span className={styles.small} style={{ display: 'block' }}>{[customer.CustomerNumber, customer.City].filter(Boolean).join(' · ')}</span>
        </button>
      ))}
    </div>
  );
}

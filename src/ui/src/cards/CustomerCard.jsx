import Facts from './Facts.jsx';
import styles from './Cards.module.css';

export default function CustomerCard({ customer, isBusy, onSend }) {
  const { CustomerNumber, FullName, City, ...others } = customer;
  return (
    <article className={styles.card}>
      <h3 className={styles.title}>{FullName}</h3>
      <p className={styles.small}>{[CustomerNumber, City].filter(Boolean).join(' · ')}</p>
      <Facts record={others} />
      <button type="button" disabled={isBusy} className={styles.more} onClick={() => onSend(`Which policies does customer ${CustomerNumber} have?`)}>Show policies</button>
    </article>
  );
}

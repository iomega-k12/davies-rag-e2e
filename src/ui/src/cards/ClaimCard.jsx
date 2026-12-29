import Badge from '../components/Badge.jsx';
import Facts from './Facts.jsx';
import styles from './Cards.module.css';

const kinds = { Paid: 'success', Approved: 'success', Rejected: 'failed' };

export default function ClaimCard({ claim }) {
  const { ClaimNumber, Status, Description, FullName, CustomerNumber, ...others } = claim;
  return (
    <article className={styles.card}>
      <div className={styles.row}>
        <div>
          <h3 className={styles.title}>{ClaimNumber}</h3>
          <p className={styles.small}>{[Description, FullName, CustomerNumber].filter(Boolean).join(' · ')}</p>
        </div>
        <Badge kind={kinds[Status] ?? 'quiet'} icon={null}>{Status}</Badge>
      </div>
      <Facts record={others} />
    </article>
  );
}

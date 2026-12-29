import styles from './PreferenceFields.module.css';

/** A text field, or a list if there are options. */
export default function Field({ name, label, value, options, placeholder, hint, problem, onChange }) {
  const common = {
    id: name, value, onChange: (event) => onChange(event.target.value),
    'aria-invalid': Boolean(problem), 'aria-describedby': problem || hint ? `${name}-note` : undefined,
  };
  return (
    <div className={styles.field}>
      <label htmlFor={name}>{label}</label>
      {options ? (
        <select {...common}>
          <option value="">Not set</option>
          {options.map((option) => <option key={option}>{option}</option>)}
        </select>
      ) : <input type="text" placeholder={placeholder} {...common} />}
      {(problem || hint) && <span id={`${name}-note`} className={problem ? styles.problem : styles.hint}>{problem ?? hint}</span>}
    </div>
  );
}

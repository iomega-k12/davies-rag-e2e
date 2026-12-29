import { cities, preferences as labels } from '../text/labels.js';
import Choice from './Choice.jsx';
import Field from './Field.jsx';
import styles from './PreferenceFields.module.css';

const units = [{ value: 'C', text: 'Celsius (°C)' }, { value: 'F', text: 'Fahrenheit (°F)' }];
const responseStyles = [{ value: 'brief', text: 'Brief' }, { value: 'detailed', text: 'Detailed' }];

/** @param problems For each wrong field, what the API said about it. */
export default function PreferenceFields({ values, problems, onChange }) {
  const field = (name) => ({ name, label: labels[name], value: values[name] ?? '', problem: problems[name]?.[0], onChange: (value) => onChange(name, value) });
  return (
    <>
      <Field {...field('displayName')} />
      <Field {...field('homeCity')} options={cities} />
      <Choice {...field('temperatureUnit')} options={units} />
      <Choice {...field('responseStyle')} options={responseStyles} />
      <div className={styles.others}>
        <Field {...field('languages')} placeholder="e.g. English, Hindi" hint="Only saved. Answers are always in English." />
        <Field {...field('food')} placeholder="e.g. Vegetarian" />
        <Field {...field('travel')} placeholder="e.g. Morning flights, window seat" />
        <Field {...field('stay')} placeholder="e.g. Quiet room near transit" />
      </div>
    </>
  );
}

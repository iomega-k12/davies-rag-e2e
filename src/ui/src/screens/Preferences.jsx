import { useCallback, useEffect, useState } from 'react';
import { getPreferences, savePreferences } from '../api/assistant.js';
import Button from '../components/Button.jsx';
import IconButton from '../components/IconButton.jsx';
import Notice from '../components/Notice.jsx';
import Panel from '../components/Panel.jsx';
import PreferenceFields from '../components/PreferenceFields.jsx';
import styles from './Preferences.module.css';

/** The eight preferences. They are read again each time, because the assistant can change them in a chat. */
export default function Preferences({ user, onClose }) {
  const [values, setValues] = useState(null);
  const [error, setError] = useState(null);
  const [isSaving, setIsSaving] = useState(false);

  const load = useCallback(async (signal) => {
    setError(null);
    try {
      setValues(await getPreferences(user.userId, signal));
    } catch (problem) {
      if (!signal?.aborted) setError(problem);
    }
  }, [user.userId]);

  useEffect(() => {
    const leaving = new AbortController();
    load(leaving.signal);
    return () => leaving.abort();
  }, [load]);

  const save = async (event) => {
    event.preventDefault();
    setIsSaving(true);
    setError(null);
    try {
      await savePreferences(user.userId, values);
      onClose();
    } catch (problem) {
      setError(problem);
      setIsSaving(false);
    }
  };

  return (
    <Panel side="right" labelledBy="preferences-title" onClose={onClose}>
      <form className={styles.form} noValidate onSubmit={save}>
        <header className={styles.header}>
          <div>
            <h2 id="preferences-title">Preferences</h2>
            <p>Saved per staff ID · Synced with chat</p>
          </div>
          <IconButton icon="close" label="Close preferences" onClick={onClose} />
        </header>
        <div className={styles.fields}>
          {error && <Notice action={values ? null : 'Retry'} onAction={() => load()}>{error.message}</Notice>}
          {!values && !error && <p role="status">Loading your preferences...</p>}
          {values && <PreferenceFields values={values} problems={error?.fields ?? {}} onChange={(name, value) => setValues({ ...values, [name]: value })} />}
        </div>
        <footer className={styles.footer}>
          <Button onClick={onClose}>Cancel</Button>
          <Button kind="primary" type="submit" disabled={!values || isSaving}>Save preferences</Button>
        </footer>
      </form>
    </Panel>
  );
}

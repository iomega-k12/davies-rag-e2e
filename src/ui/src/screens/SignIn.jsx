import { useRef, useState } from 'react';
import { signIn } from '../api/assistant.js';
import Button from '../components/Button.jsx';
import Icon from '../components/Icon.jsx';
import IconButton from '../components/IconButton.jsx';
import Notice from '../components/Notice.jsx';
import { demoUsers } from '../text/demoUsers.js';
import { cities } from '../text/labels.js';
import styles from './SignIn.module.css';

export default function SignIn({ theme, onSignedIn }) {
  const [userId, setUserId] = useState('');
  const [problem, setProblem] = useState(null);
  const [isOffline, setIsOffline] = useState(false);
  const [isWaiting, setIsWaiting] = useState(false);
  const input = useRef(null);

  const reject = (message) => {
    setProblem(message);
    input.current.focus();
  };
  const enter = async (id) => {
    setIsOffline(false);
    setProblem(null);
    if (!id) return reject('Please enter a Staff User ID.');

    setIsWaiting(true);
    try {
      onSignedIn(await signIn(id));
    } catch (error) {
      setIsWaiting(false);
      if (error.isUnreachable) setIsOffline(true);
      else reject(error.message);
    }
  };
  const submit = (event) => {
    event.preventDefault();
    enter(userId.trim());
  };
  const choose = (user) => {
    setUserId(user.userId);
    enter(user.userId);
  };

  return (
    <div className={styles.screen}>
      <aside className={styles.brand}>
        <div className={styles.brandTop}>
          <span className={styles.logo}><Icon name="support_agent" size={24} /></span>
          <span className={styles.name}>Customer Assistant</span>
          <IconButton className={styles.theme} kind="rail" icon={theme.isDark ? 'light_mode' : 'dark_mode'} label={theme.isDark ? 'Light mode' : 'Dark mode'} onClick={theme.toggle} />
        </div>
        <div className={styles.claim}>
          <h1>Quick answers for support &amp; account teams.</h1>
          <p>Look up customer accounts, check local time and weather across five Indian cities, and keep your workspace preferences synced.</p>
        </div>
        <div className={styles.cities}>
          <h2>SUPPORTED CITIES</h2>
          <p>{cities.join(' · ')}</p>
        </div>
      </aside>

      <main className={styles.main}>
        <section aria-labelledby="sign-in-title" className={styles.card}>
          <div>
            <h2 id="sign-in-title" className={styles.title}>Sign in to workspace</h2>
            <p className={styles.intro}>Choose a sample user, or enter your staff ID.</p>
          </div>

          {isOffline && (
            <Notice icon="wifi_off" title="Cannot reach the server" action="Dismiss" onAction={() => setIsOffline(false)}>
              Check your connection and try signing in again.
            </Notice>
          )}

          <div role="group" aria-labelledby="demo-users" className={styles.users}>
            <span id="demo-users" className={styles.hint}>Sample users</span>
            {demoUsers.map((user) => (
              <button key={user.userId} type="button" disabled={isWaiting} onClick={() => choose(user)}>
                <Icon name="person" size={16} />{user.name}<span className={styles.region}>{user.region}</span>
              </button>
            ))}
          </div>

          <form className={styles.form} noValidate onSubmit={submit}>
            <label htmlFor="staff-id">Staff User ID</label>
            <input
              id="staff-id" ref={input} type="text" autoFocus autoComplete="username" autoCapitalize="none" spellCheck="false" placeholder="e.g. ananya.rao"
              value={userId} onChange={(event) => setUserId(event.target.value)}
              aria-invalid={problem !== null} aria-describedby={problem ? 'staff-id-problem staff-id-hint' : 'staff-id-hint'}
            />
            <span id="staff-id-hint" className={styles.hint}>No password required for this preview.</span>
            {problem && <span id="staff-id-problem" role="alert" className={styles.problem}><Icon name="error" size={16} />{problem}</span>}
            <Button kind="primary" type="submit" disabled={isWaiting}>Continue to chat<Icon name="arrow_forward" size={18} /></Button>
          </form>

          <div className={styles.or}>OR</div>
          <Button className={styles.sso} icon="corporate_fare" disabled>Company SSO (coming soon)</Button>
          <div className={styles.bottom}>
            <button type="button" onClick={() => setIsOffline(!isOffline)}>Preview server-offline state</button>
          </div>
        </section>
      </main>
    </div>
  );
}

import Chat from './screens/Chat.jsx';
import SignIn from './screens/SignIn.jsx';
import { useSession } from './state/useSession.js';
import { useTheme } from './state/useTheme.js';

export default function App() {
  const { user, signIn, signOut } = useSession();
  const theme = useTheme();

  // The key gives every user a fresh screen, so nothing of the user before can stay visible.
  return user
    ? <Chat key={user.userId} user={user} theme={theme} onSwitchUser={signOut} />
    : <SignIn theme={theme} onSignedIn={signIn} />;
}

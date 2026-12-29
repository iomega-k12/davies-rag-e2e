import { useState } from 'react';

const key = 'customer-assistant.user';

/** The signed-in user. Kept for one browser tab only, so two tabs can show two users side by side. */
export function useSession() {
  const [user, setUser] = useState(read);

  const signIn = (reply) => {
    const found = { userId: reply.userId, displayName: reply.displayName, group: reply.group };
    sessionStorage.setItem(key, JSON.stringify(found));
    setUser(found);
  };
  const signOut = () => {
    sessionStorage.removeItem(key);
    setUser(null);
  };
  return { user, signIn, signOut };
}

function read() {
  try {
    return JSON.parse(sessionStorage.getItem(key));
  } catch {
    return null;
  }
}

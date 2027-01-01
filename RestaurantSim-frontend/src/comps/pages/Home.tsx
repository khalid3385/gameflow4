import { useLocation } from "react-router";
import { useAuth } from "../../auth/AuthContext";
import PausedSessions from "./createSession/PausedSessions";

export default function Home() {
  const { user, loading } = useAuth();
  const { state } = useLocation();

  return (
    <div className="mx-auto w-full max-w-3xl px-6 py-10">
      {state?.paused && (
        <p
          role="status"
          className="
            mb-6 rounded-xl border border-context-border
            bg-surface p-5
          "
        >
          The host paused the session for today.
          Ask for a new team code next time.
        </p>
      )}

      {user ? (
        <PausedSessions key={user.id} />
      ) : !loading && !state?.paused ? (
        <p className="text-center text-muted-text">
          Choose Join to enter your team code.
        </p>
      ) : null}
    </div>
  );
}
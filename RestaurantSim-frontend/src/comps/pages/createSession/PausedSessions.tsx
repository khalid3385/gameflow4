import { useEffect, useState } from "react";
import { useNavigate } from "react-router";
import Button from "../../util/Button";

import {
  HOST_SESSION_KEY,
} from "../../util/sessionStorage";

import { writeTabValue } from "../../util/tabStorage";

type PausedSession = {
  id: number;
  pausedAtUtc: string;
  teamNames: string[];
};

export default function PausedSessions() {
  const navigate = useNavigate();

  const [sessions, setSessions] = useState<
    PausedSession[] | null
  >(null);

  const [resuming, setResuming] = useState<number | null>(
    null,
  );

  const [error, setError] = useState("");

  // Retrieve the logged-in host's paused sessions.
  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;

    async function load() {
      try {
        const response = await fetch("/sessions/paused", {
          signal,
          cache: "no-store",
        });

        if (!response.ok) {
          throw new Error();
        }

        const saved: PausedSession[] = await response.json();

        if (!signal.aborted) {
          setSessions(saved);
        }
      } catch {
        if (!signal.aborted) {
          setError(
            "Could not load paused sessions. Refresh to try again.",
          );
        }
      }
    }

    void load();

    return () => controller.abort();
  }, []);

  async function resume(id: number) {
    if (resuming !== null) return;

    setResuming(id);
    setError("");

    try {
      const response = await fetch(
        `/sessions/${id}/resume`,
        {
          method: "POST",
          credentials: "include",
        },
      );

      if (response.status !== 204) {
        const problem = await response
          .json()
          .catch(() => null);

        setError(
          problem?.error ??
            "Could not resume this session. Refresh and try again.",
        );

        return;
      }

      // Remember which session the host has resumed.
      writeTabValue(HOST_SESSION_KEY, String(id));

      // The create page retrieves the updated session.
      void navigate("/create");
    } catch {
      setError(
        "Could not reach the server. Refresh and try again.",
      );
    } finally {
      setResuming(null);
    }
  }

  return (
    <section aria-labelledby="paused-sessions">
      <h1
        id="paused-sessions"
        className="text-3xl font-medium"
      >
        Paused sessions
      </h1>

      {error && (
        <p role="alert" className="mt-3 text-red-800">
          {error}
        </p>
      )}

      {!sessions && !error && (
        <p role="status">Loading sessions...</p>
      )}

      {sessions?.length === 0 && (
        <p className="mt-3">
          No paused sessions. Choose Create to start a new one.
        </p>
      )}

      {!!sessions?.length && (
        <p className="mt-2 text-muted-text">
          Resume to issue new join codes for the same teams.
        </p>
      )}

      <ul className="mt-6 grid gap-3">
        {sessions?.map(({ id, pausedAtUtc, teamNames }) => (
          <li
            key={id}
            className="
              flex flex-wrap items-center justify-between
              gap-4 rounded-xl border border-context-border
              bg-surface p-5
            "
          >
            <div className="min-w-0 flex-1">
              <h2 className="font-semibold">
                Session #{id}
              </h2>

              <p className="mt-1 break-words">
                {teamNames.join(" · ")}
              </p>

              <p className="mt-2 text-sm text-muted-text">
                Paused{" "}
                <time dateTime={pausedAtUtc}>
                  {new Date(pausedAtUtc).toLocaleString()}
                </time>
              </p>
            </div>

            <Button
              type="button"
              className="
                bg-primary text-white disabled:opacity-60
              "
              disabled={resuming !== null}
              onClick={() => void resume(id)}
            >
              {resuming === id
                ? "Resuming..."
                : "Resume Session"}
            </Button>
          </li>
        ))}
      </ul>
    </section>
  );
}
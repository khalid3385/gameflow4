import { CardHeader } from "../../util/card/CardHeader";
import { Card2 } from "../../util/card/Card2";
import { Link, useNavigate } from "react-router";
import { readTabValue, writeTabValue } from "../../util/tabStorage";
import { useState } from "react";

import { useHostSession, type CreatedSession } from "../../util/useHostSession";
import Button, { SubmitButton } from "../../util/Button";
import { ErrorMessage } from "../../util/TextInput";
import CreateTeamForm from "./CreateTeamForm";
import CreatedTeamRow from "./CreatedTeam";

import { forgetSession, HOST_SESSION_KEY } from "../../util/sessionStorage";

export type CreatedTeam = {
  index?: number;
  name: string;
  joinCode?: string;
  profileNumber: number;
  memberNames?: string[];
};

function readSessionId() {
  const id = Number(readTabValue(HOST_SESSION_KEY));
  return Number.isSafeInteger(id) && id > 0 ? id : null;
}

const MAX_TEAMS = 8;

const CreateSession = () => {
  const [teams, setTeams] = useState<CreatedTeam[]>([]);
  const [session, setSession] = useState<CreatedSession | null>(null);
  const [createError, setCreateError] = useState<string | null>(null);
  const [isCreating, setIsCreating] = useState(false);
  const [isStarting, setIsStarting] = useState(false);
  const [closing, setClosing] = useState<"pause" | "stop" | null>(null);

  const busy = isStarting || closing !== null;

  const [sessionId, setSessionId] = useState(readSessionId);

  const liveError = useHostSession(sessionId, setSession);

  const navigate = useNavigate();

  // Create a new game session.
  async function createSession() {
    setCreateError(null);
    setIsCreating(true);

    try {
      const response = await fetch("/sessions", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
        },
        credentials: "include",
        body: JSON.stringify({ teams }),
      });

      if (response.status === 401) {
        setCreateError("Please log in to create a session.");
        return;
      }

      if (!response.ok) {
        const problem: { error?: string } | null = await response
          .json()
          .catch(() => null);

        setCreateError(problem?.error ?? "Could not create the session.");

        return;
      }

      const created: CreatedSession = await response.json();

      setSession(created);
      setSessionId(created.id);
      writeTabValue(HOST_SESSION_KEY, String(created.id));
      setTeams([]);
    } catch {
      setCreateError("Could not create the session. Please try again.");
    } finally {
      setIsCreating(false);
    }
  }

  // Start the existing game session.
  async function startSession() {
    if (!session) return;

    setCreateError(null);
    setIsStarting(true);

    try {
      const response = await fetch(`/sessions/${session.id}/start`, {
        method: "POST",
        credentials: "include",
      });

      if (response.status === 401) {
        setCreateError("Please log in to start the session.");
        return;
      }

      if (!response.ok) {
        const problem: { error?: string } | null = await response
          .json()
          .catch(() => null);

        setCreateError(problem?.error ?? "Could not start the session.");

        return;
      }

      const result: { startedAtUtc: string } = await response.json();

      setSession({
        ...session,
        startedAtUtc: result.startedAtUtc,
      });
    } catch {
      setCreateError("Could not start the session. Please try again.");
    } finally {
      setIsStarting(false);
    }
  }
  async function closeSession(action: "pause" | "stop") {
    if (!session || busy) return;

    const pause = action === "pause";

    const message = pause
      ? "Pause for today and send everyone home? Teams and names are saved. Unsaved gameplay will be lost. Teams will need new codes next time."
      : "Stop this session for everyone? All teams and game data will be permanently deleted.";

    if (!window.confirm(message)) return;

    setCreateError(null);
    setClosing(action);

    try {
      const response = await fetch(
        `/sessions/${session.id}${pause ? "/pause" : ""}`,
        {
          method: pause ? "POST" : "DELETE",
          credentials: "include",
        },
      );

      if (response.status === 401 || response.status === 403) {
        setCreateError(`Sign in as the session host to ${action} the session.`);

        return;
      }

      if (
        response.status !== 204 &&
        !(action === "stop" && response.status === 404)
      ) {
        const problem = await response.json().catch(() => null);

        setCreateError(
          problem?.error ??
            `Could not ${action} the session. Refresh and try again.`,
        );

        return;
      }

      forgetSession(session.id);

      void navigate("/", {
        replace: true,
      });
    } catch {
      setCreateError(`Could not ${action} the session. Please try again.`);
    } finally {
      setClosing(null);
    }
  }

  // Add a team before creating the session.
  function addTeam(_teamName: string, _profileNumber: number) {
    const cleanedName = _teamName.trim();

    setTeams((currentTeams) => [
      ...currentTeams,
      {
        name: cleanedName,
        profileNumber: _profileNumber,
      },
    ]);
  }

  // Remove a team before creating the session.
  function removeTeam(indexToRemove: number) {
    setTeams((currentTeams) =>
      currentTeams.filter((_, i) => i !== indexToRemove),
    );
  }

  // Restore an existing session.
  if (sessionId !== null && !session) {
    return liveError ? (
      <p role="alert">{liveError}</p>
    ) : (
      <p role="status">Restoring your session...</p>
    );
  }

  const hasStarted = Boolean(session?.startedAtUtc);

  return (
    <div className="flex flex-col m-10">
      <Card2 className="flex flex-col gap-5 flex-1">
        <CardHeader
          title={session ? `Session #${session.id}` : "Create Session"}
          size="lg"
          description={
            session
              ? "Share the current codes with the teams. Each team uses one device."
              : "Set up your teams and assign their profile numbers."
          }
          align="left"
          className="mb-5"
        />

        <section className="flex flex-col flex-1 min-h-0 justify-start items-start">
          {/* Team creation form */}
          {!session && (
            <>
              <CardHeader
                className="mb-2"
                title="Create Teams"
                size="md"
                align="left"
              />

              <fieldset
                disabled={isCreating || teams.length >= MAX_TEAMS}
                className="min-w-0 w-full"
              >
                <CreateTeamForm
                  handleAddTeam={addTeam}
                  usedProfiles={teams.map((t) => t.profileNumber)}
                />
              </fieldset>
            </>
          )}

          {/* Current or created teams */}
          <div className="mt-4 w-full p-5 border border-context-border rounded-xl flex flex-col">
            <div className="flex flex-col gap-3 min-h-0 max-h-full flex-1">
              <CardHeader
                align="left"
                className="shrink-0 border-b pb-4 border-context-border"
                title={session ? "Generated Team Join Codes" : "Current Teams"}
                size="sm"
                description={
                  session
                    ? "Only the codes shown here work for this session."
                    : "Join codes are generated next."
                }
              />

              {teams.length > 0 || session ? (
                <div className="flex-1 max-h-75 h-75 overflow-y-auto flex flex-col gap-4 pr-1">
                  {(session?.teams || teams).map((t, i) => (
                    <CreatedTeamRow
                      key={`${t.name}-${i}`}
                      {...t}
                      index={i + 1}
                      joinCode={session ? t.joinCode : undefined}
                      onRemove={session ? undefined : () => removeTeam(i)}
                    />
                  ))}
                </div>
              ) : (
                <div className="size-full flex-1 flex justify-center items-center">
                  <p className="text-center text-muted-text">
                    No teams created yet.
                  </p>
                </div>
              )}
            </div>
          </div>
        </section>

        {/* Session actions */}
        <section className="flex flex-col items-start gap-2">
          <div className="mt-2 flex flex-wrap items-center gap-3">
            {!session && (
              <SubmitButton
                onClick={createSession}
                disabled={isCreating || teams.length === 0}
                text="Create Session & Generate Codes"
              />
            )}

            {session && (
              <>
                {hasStarted ? (
                  <Button
                    type="button"
                    className="
              bg-primary text-white disabled:opacity-60
            "
                    disabled={busy}
                    onClick={() => void closeSession("pause")}
                  >
                    {closing === "pause" ? "Pausing..." : "Pause for Today"}
                  </Button>
                ) : (
                  <SubmitButton
                    onClick={startSession}
                    disabled={busy}
                    text={isStarting ? "Starting..." : "Start Simulation"}
                  />
                )}

                <Link
                  to={`/host-dashboard/${session.id}`}
                  className="
            rounded-xl border border-strong-border
            px-4 py-1.5
          "
                >
                  Open Dashboard
                </Link>

                <Button
                  type="button"
                  disabled={busy}
                  className="
            border border-red-700 text-red-700
            not-disabled:hover:bg-red-50
            disabled:opacity-60
          "
                  onClick={() => void closeSession("stop")}
                >
                  {closing === "stop" ? "Stopping..." : "Stop Session"}
                </Button>
              </>
            )}
          </div>

          {/* Live connection status */}
          {liveError && <p role="status">{liveError}</p>}

          {/* Error handling */}
          {createError && (
            <div role="alert">
              <ErrorMessage errorContent={createError} />
            </div>
          )}
        </section>
      </Card2>
    </div>
  );
};

export default CreateSession;

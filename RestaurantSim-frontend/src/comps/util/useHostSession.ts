import { HubConnectionBuilder } from "@microsoft/signalr";
import { useEffect, useState } from "react";
import { useNavigate } from "react-router";

import type {
  CreatedTeam,
} from "../pages/createSession/CreateSession";

import { forgetSession } from "./sessionStorage";

export type CreatedSession = {
  id: number;
  createdAtUtc: string;
  startedAtUtc: string | null;
  teams: CreatedTeam[];
};

export function useHostSession(
  sessionId: number | null,
  onUpdate?: (session: CreatedSession) => void,
) {
  const [liveError, setLiveError] = useState("");

  const navigate = useNavigate();

  useEffect(() => {
    if (sessionId === null) return;

    const connection = new HubConnectionBuilder()
      .withUrl("/hubs/session-members")
      .withAutomaticReconnect()
      .build();

    let active = true;
    let readVersion = 0;

    async function refreshSession() {
      const version = ++readVersion;

      try {
        const latestSession =
          await connection.invoke<CreatedSession | null>(
            "GetSession",
            sessionId,
          );

        if (!active || version !== readVersion) return;

        // The session has been paused or stopped,
        // or is no longer available to this host.
        if (!latestSession) {
          forgetSession(sessionId!);

          void navigate("/", {
            replace: true,
          });

          return;
        }

        // Update the component if it needs the session data.
        onUpdate?.(latestSession);

        setLiveError("");
      } catch {
        if (active && version === readVersion) {
          setLiveError(
            "Could not load team members. Refresh to retry.",
          );
        }
      }
    }

    connection.on(
      "SessionMembersChanged",
      (changedId: number) => {
        if (changedId === sessionId) {
          void refreshSession();
        }
      },
    );

    connection.onreconnecting(() => {
      readVersion++;

      if (active) {
        setLiveError(
          "Reconnecting live member updates...",
        );
      }
    });

    connection.onreconnected(
      () => void refreshSession(),
    );

    connection.onclose(() => {
      readVersion++;

      if (active) {
        setLiveError(
          "Live updates disconnected. Refresh to retry.",
        );
      }
    });

    void connection
      .start()
      .then(refreshSession)
      .catch(() => {
        if (active) {
          setLiveError(
            "Could not connect to live updates. Refresh to retry.",
          );
        }
      });

    return () => {
      active = false;

      void connection.stop().catch(() => {});
    };
  }, [sessionId, navigate, onUpdate]);

  return liveError;
}
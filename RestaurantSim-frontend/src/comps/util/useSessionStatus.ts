import {
  HubConnectionBuilder,
  HubConnectionState,
} from "@microsoft/signalr";

import { useEffect, useState } from "react";
import { useNavigate } from "react-router";
import { forgetSession } from "./sessionStorage";

type Status = "waiting" | "running" | "stopped";

export function useSessionStatus(
  sessionId?: number,
  joinCode?: string | null,
) {
  const navigate = useNavigate();

  const [last, setLast] = useState<{
    id: number;
    status: Status;
  }>();

  useEffect(() => {
    if (!sessionId) return;

    const id = sessionId;

    if (!joinCode) {
      void navigate("/", { replace: true });
      return;
    }

    const connection = new HubConnectionBuilder()
      .withUrl("/hubs/session-members")
      .withAutomaticReconnect()
      .build();

    let active = true;
    let version = 0;
    let retry: number;

    function apply(status: Status | null) {
      if (!active) return;

      // The session has stopped or no longer exists.
      if (!status || status === "stopped") {
        active = false;

        forgetSession(id);

        void navigate("/", {
          replace: true,
        });

        return;
      }

      setLast({ id, status });
    }

    // Listen for changes sent by the backend.
    connection.on(
      "SessionStatusChanged",
      (changedId: number, status: Status) => {
        if (changedId !== id) return;

        version++;

        apply(status);
      },
    );

    async function subscribe() {
      const current = ++version;

      try {
        const status = await connection.invoke<Status | null>(
          "WatchSession",
          id,
          joinCode,
        );

        // Ignore an older response if a newer
        // live event has already arrived.
        if (current === version) {
          apply(status);
        }
      } catch {
        if (
          active &&
          connection.state === HubConnectionState.Connected
        ) {
          await connection.stop();
        }
      }
    }

    function retryStart() {
      if (!active) return;

      window.clearTimeout(retry);

      retry = window.setTimeout(start, 5000);
    }

    function start() {
      if (active) {
        void connection
          .start()
          .then(subscribe)
          .catch(retryStart);
      }
    }

    // Rejoin the group after reconnecting.
    connection.onreconnected(subscribe);

    // Retry if SignalR completely disconnects.
    connection.onclose(retryStart);

    start();

    return () => {
      active = false;

      window.clearTimeout(retry);

      void connection.stop();
    };
  }, [sessionId, joinCode, navigate]);

  return last && last.id === sessionId
    ? last.status
    : undefined;
}
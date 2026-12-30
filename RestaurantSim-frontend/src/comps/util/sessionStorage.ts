import { readTabValue, writeTabValue } from "./tabStorage";

export const HOST_SESSION_KEY =
  "restauflow.hostSessionId";

export const JOIN_CODE_KEY =
  "restauflow.joinCode";

export const JOINED_SESSION_KEY =
  "restauflow.joinedSessionId";

export function forgetTeam() {
  writeTabValue(JOIN_CODE_KEY, null);
  writeTabValue(JOINED_SESSION_KEY, null);
}

export function forgetSession(id: number) {
  if (readTabValue(HOST_SESSION_KEY) === String(id)) {
    writeTabValue(HOST_SESSION_KEY, null);
  }

  if (readTabValue(JOINED_SESSION_KEY) === String(id)) {
    forgetTeam();
  }
}
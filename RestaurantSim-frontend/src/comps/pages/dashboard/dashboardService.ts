import {
  dummyDashboardData,
  finishedDashboardData,
} from "./dashboardData";

import type { DashboardResponse } from "./dashboardTypes";

export async function getDashboardData(
  gameSessionId: number,
  finishedPreview: boolean = false
): Promise<DashboardResponse> {

  if (gameSessionId !== dummyDashboardData.gameSessionId) {
    throw new Error("Game session not found.");
  }

  return finishedPreview
    ? finishedDashboardData
    : dummyDashboardData;
}
export async function getHostDashboardData(
  gameSessionId: number
): Promise<DashboardResponse> {
  const response = await fetch(
    `/sessions/${gameSessionId}/dashboard`,
    {
      credentials: "include",
    }
  );

  if (!response.ok) {
    throw new Error("Could not load dashboard data.");
  }

  return response.json();
}

export async function getPlayerDashboardData(
  joinCode: string,
  finalResults = false,
  signal?: AbortSignal
): Promise<DashboardResponse> {
  const endpoint = finalResults
    ? "/teams/final-results"
    : "/teams/dashboard";

  const response = await fetch(endpoint, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
    },
    body: JSON.stringify({ joinCode }),
    signal,
  });

  if (!response.ok) {
    throw new Error("Could not load dashboard data.");
  }

  return response.json();
}
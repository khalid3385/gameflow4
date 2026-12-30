export type TeamMember = { id: number; name: string };

export type TeamLookup = {
  id: number;
  name: string;
  joinCode: string;
  profileNumber: number;
  members: TeamMember[];
  gameStarted: boolean;
};

export type TeamKpiObjectiveItem = {
  index: number;
  naam: string;
  gewicht: number;
  gekozen: boolean;
};

export type TeamKpiObjectiveResult = {
  teamId: number;
  teamNaam: string;
  profielNaam: string;
  doelstellingen: TeamKpiObjectiveItem[];
};

function sendTeamRequest(
  path: string,
  method: "POST" | "DELETE",
  body: { joinCode: string; name?: string },
  signal?: AbortSignal,
) {
  return fetch(path, {
    method,
    headers: { "Content-Type": "application/json" },
    credentials: "omit",
    body: JSON.stringify(body),
    signal,
  });
}

export function lookupTeam(joinCode: string, signal?: AbortSignal) {
  return sendTeamRequest("/teams/join", "POST", { joinCode: joinCode.trim() }, signal);
}

async function requireSuccess(response: Response) {
  if (response.ok) return;

  const problem: { error?: string } | null = await response.json().catch(() => null);
  throw new Error(problem?.error ?? "Could not update the team members.");
}

export async function addTeamMember(joinCode: string, name: string): Promise<TeamMember> {
  const response = await sendTeamRequest("/teams/members", "POST", { joinCode, name });
  await requireSuccess(response);
  return response.json();
}

export async function deleteTeamMember(joinCode: string, memberId: number) {
  const response = await sendTeamRequest(`/teams/members/${memberId}`, "DELETE", { joinCode });
  if (response.status !== 404) await requireSuccess(response);
}
async function readKpiError(response: Response): Promise<string> {
  const problem: { error?: string; message?: string } | null =
    await response.json().catch(() => null);

  return (
    problem?.error ??
    problem?.message ??
    `Er is iets misgegaan (HTTP ${response.status}).`
  );
}

export async function getTeamKpiObjectives(
  joinCode: string,
  signal?: AbortSignal,
): Promise<TeamKpiObjectiveResult | null> {
  const response = await fetch(
    `/teams/${encodeURIComponent(joinCode.trim())}/kpi-objectives`,
    {
      method: "GET",
      credentials: "omit",
      signal,
    },
  );

  // Een 404 betekent dat er nog geen drie KPI's zijn opgeslagen.
  if (response.status === 404) {
    return null;
  }

  if (!response.ok) {
    throw new Error(await readKpiError(response));
  }

  return response.json();
}

export async function saveTeamKpiObjectives(
  joinCode: string,
  gekozenDoelen: number[],
): Promise<TeamKpiObjectiveResult> {
  const response = await fetch(
    `/teams/${encodeURIComponent(joinCode.trim())}/kpi-objectives`,
    {
      method: "PUT",
      headers: {
        "Content-Type": "application/json",
      },
      credentials: "omit",
      body: JSON.stringify({
        gekozenDoelen,
      }),
    },
  );

  if (!response.ok) {
    throw new Error(await readKpiError(response));
  }

  return response.json();
}
export type TeamMember = { id: number; name: string };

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

export type SavedProfielWaarde = {
  id: number;
  teamId: number;
  kpiNaam: string;
  beginwaarde: number;
  isGekozen: boolean;
};

export async function saveProfielWaarden(
  joinCode: string,
  gekozenDoelstellingen: number[]
): Promise<SavedProfielWaarde[]> {
  const response = await fetch("/teams/profielwaarden", {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
    },
    body: JSON.stringify({
      joinCode,
      gekozenDoelstellingen,
    }),
  });

  if (!response.ok) {
    const body = await response.json().catch(() => null);

    throw new Error(
      body?.error ?? "De profielwaarden konden niet worden opgeslagen."
    );
  }

  return response.json();
}

export async function getSavedProfielWaarden(
  joinCode: string,
  signal?: AbortSignal
): Promise<SavedProfielWaarde[]> {
  const response = await fetch("/teams/profielwaarden/ophalen", {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
    },
    body: JSON.stringify({ joinCode }),
    signal,
  });

  if (!response.ok) {
    throw new Error(
      "De opgeslagen profielwaarden konden niet worden opgehaald."
    );
  }

  return response.json();
}
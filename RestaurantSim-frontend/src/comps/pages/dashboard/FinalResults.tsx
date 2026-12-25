import { useState, useEffect } from "react";

import {
  getDashboardData,
  getPlayerDashboardData,
} from "./dashboardService";

import type { DashboardResponse } from "./dashboardTypes";

import {
  doelstellingen,
  restaurantProfielen,
} from "../../../Components/RestaurantProfielen/ProfielGegevens";

type FinalResultsProps = {
  joinCode?: string;
  teamId?: number;
};

type FinalResultsResponse = DashboardResponse & {
  competitionFinished?: boolean;
};

export default function FinalResults({
  joinCode,
  teamId = 1,
}: FinalResultsProps) {
  return (
    <FinalResultsContent
      key={JSON.stringify([joinCode, teamId])}
      joinCode={joinCode}
      teamId={teamId}
    />
  );
}

function FinalResultsContent({
  joinCode,
  teamId,
}: {
  joinCode: string | undefined;
  teamId: number;
}) {
  const [data, setData] =
    useState<FinalResultsResponse | null>(null);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Retrieve and automatically refresh final results.
  useEffect(() => {
    const controller = new AbortController();

    let requesting = false;

    async function loadData() {
      if (requesting || controller.signal.aborted) return;

      requesting = true;

      try {
        const result = joinCode
          ? await getPlayerDashboardData(
              joinCode,
              true,
              controller.signal
            )
          : await getDashboardData(1, true);

        if (controller.signal.aborted) return;

        setData(result);
        setError(null);
      } catch {
        if (!controller.signal.aborted) {
          setError("Could not load final results.");
        }
      } finally {
        requesting = false;

        if (!controller.signal.aborted) {
          setLoading(false);
        }
      }
    }

    void loadData();

    const interval = joinCode
      ? window.setInterval(loadData, 5000)
      : undefined;

    return () => {
      controller.abort();
      window.clearInterval(interval);
    };
  }, [joinCode]);

  // Loading and error handling.
  if (loading) {
    return <p className="p-6">Loading final results...</p>;
  }

  if (error || !data) {
    return (
      <p className="p-6">
        {error || "No data available."}
      </p>
    );
  }

  // Check whether all available rounds have been completed.
  const allRoundsFinished =
    data.rounds.length > 0 &&
    data.rounds.every(
      (round) => round.rondeStatus === "Afgerond"
    );

  // Live sessions require explicit backend confirmation.
  const competitionFinished = joinCode
    ? data.competitionFinished === true && allRoundsFinished
    : allRoundsFinished;

  // Prevent players from viewing final results too early.
  if (!competitionFinished) {
    return (
      <div className="w-full max-w-7xl mx-auto p-6 text-main-text">

        <h1 className="text-3xl font-semibold">
          Eindresultaten
        </h1>

        <div className="bg-surface border border-context-border rounded-xl p-6 mt-6">

          <h2 className="text-xl font-semibold">
            De competitie is nog niet afgelopen.
          </h2>

          <p className="text-muted-text mt-2">
            De eindresultaten worden beschikbaar zodra
            de competitie volledig is afgerond.
          </p>

          {joinCode && (
            <p className="text-sm text-muted-text mt-4">
              Deze pagina wordt automatisch bijgewerkt.
            </p>
          )}

        </div>

      </div>
    );
  }

  // Retrieve the final completed round.
  const finalRound = [...data.rounds].sort(
    (a, b) => b.rondeNummer - a.rondeNummer
  )[0];

  // Retrieve the current team.
  const team = data.teams.find(
    (team) => team.id === teamId
  );

  if (!team) {
    return <p className="p-6">Team not found.</p>;
  }

  // Retrieve the restaurant profile.
  const profile = restaurantProfielen.find(
    (profile) => profile.id === team.profileNumber
  );

  // Retrieve the team's saved starting values.
  const teamProfileValues = (data.profielWaarden ?? []).filter(
    (item) => item.teamId === teamId
  );

  // Retrieve final KPI results for the current team.
  const finalKPIs = data.kpis.filter(
    (kpi) =>
      kpi.teamId === teamId &&
      kpi.rondeId === finalRound.id
  );

  // Retrieve KPI names for the final results.
  const finalKpiNames = [
    ...new Set([
      ...doelstellingen,

      ...teamProfileValues.map((item) => item.kpiNaam),

      ...data.kpis
        .filter((item) => item.rondeId === finalRound.id)
        .map((item) => item.kpiNaam),
    ]),
  ];

  // Rank teams using their stored competition points.
  const rankedTeams = [...data.teams].sort(
    (a, b) => b.punten - a.punten
  );

  // Determine the current team's ranking.
  const ownRank =
    rankedTeams.findIndex(
      (item) => item.punten === team.punten
    ) + 1;

  return (
    <div className="w-full max-w-7xl mx-auto p-6 text-main-text">

      {/* Final results header */}
      <h1 className="text-3xl font-semibold">
        Eindresultaten
      </h1>

      <p className="mt-2 text-muted-text">
        {team.name} | {profile?.naam ?? "Onbekend profiel"}
      </p>

      <p className="mt-2 text-green-600 font-semibold">
        Competitie afgerond
      </p>

      <p className="text-sm text-muted-text">
        {joinCode ? "Live session" : "Preview - dummy data"}
      </p>

      {/* Competition summary */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mt-6">

        <div className="bg-surface border border-context-border rounded-xl p-5">

          <h2>Eindpositie</h2>

          <p className="text-3xl font-semibold mt-2">
            #{ownRank}
          </p>

        </div>

        <div className="bg-surface border border-context-border rounded-xl p-5">

          <h2>Onze punten</h2>

          <p className="text-3xl font-semibold mt-2">
            {team.punten}
          </p>

        </div>

        <div className="bg-surface border border-context-border rounded-xl p-5">

          <h2>Afgeronde rondes</h2>

          <p className="text-3xl font-semibold mt-2">
            {data.rounds.length}
          </p>

        </div>

      </div>

      {/* Final ranking */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        Eindrangschikking
      </h2>

      <div className="bg-surface border border-context-border rounded-xl overflow-hidden">

        {rankedTeams.map((rankedTeam) => {
          const rank =
            rankedTeams.findIndex(
              (item) => item.punten === rankedTeam.punten
            ) + 1;

          return (
            <div
              key={rankedTeam.id}
              className="flex items-center justify-between p-4 border-b border-context-border"
            >

              <div className="flex items-center gap-4">

                <span className="text-xl font-semibold">
                  #{rank}
                </span>

                <div>
                  <span>{rankedTeam.name}</span>

                  {rankedTeam.id === teamId && (
                    <p className="text-sm text-primary">
                      Ons team
                    </p>
                  )}
                </div>

              </div>

              <span className="font-semibold">
                {rankedTeam.punten} punten
              </span>

            </div>
          );
        })}

      </div>

      {/* Own team results */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        Onze eindresultaten
      </h2>

      {finalKPIs.length === 0 && (
        <p className="text-muted-text mb-4">
          Er zijn nog geen definitieve KPI-waarden beschikbaar.
        </p>
      )}

      <div className="overflow-x-auto bg-surface border border-context-border rounded-xl">

        <table className="w-full text-left">

          <thead className="bg-surface-darker">
            <tr>
              <th className="p-4">KPI</th>
              <th className="p-4">Beginwaarde</th>
              <th className="p-4">Eindwaarde</th>
              <th className="p-4">Verschil</th>
            </tr>
          </thead>

          <tbody>

            {finalKpiNames.map((naam) => {
              const beginwaarde = teamProfileValues.find(
                (item) => item.kpiNaam === naam
              )?.beginwaarde;

              const eindwaarde = finalKPIs.find(
                (item) => item.kpiNaam === naam
              )?.waarde;

              const verschil =
                beginwaarde !== undefined &&
                eindwaarde !== undefined
                  ? eindwaarde - beginwaarde
                  : null;

              return (
                <tr
                  key={naam}
                  className="border-t border-context-border"
                >

                  <td className="p-4">{naam}</td>

                  <td className="p-4">
                    {beginwaarde ?? "—"}
                  </td>

                  <td className="p-4">
                    {eindwaarde ?? "—"}
                  </td>

                  <td className="p-4 font-medium">
                    {verschil === null
                      ? "—"
                      : `${verschil > 0 ? "+" : ""}${verschil}`}
                  </td>

                </tr>
              );
            })}

          </tbody>

        </table>

      </div>

      {/* Compare final results with other teams */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        Vergelijking met andere teams
      </h2>

      <div className="overflow-x-auto bg-surface border border-context-border rounded-xl">

        <table className="w-full text-left">

          <thead className="bg-surface-darker">
            <tr>

              <th className="p-4">KPI</th>

              {rankedTeams.map((rankedTeam) => (
                <th
                  key={rankedTeam.id}
                  className="p-4"
                >
                  {rankedTeam.name}
                </th>
              ))}

            </tr>
          </thead>

          <tbody>

            <tr className="border-t border-context-border">

              <td className="p-4">
                Restaurantprofiel
              </td>

              {rankedTeams.map((rankedTeam) => (
                <td
                  key={rankedTeam.id}
                  className="p-4"
                >
                  {restaurantProfielen.find(
                    (item) =>
                      item.id === rankedTeam.profileNumber
                  )?.naam ?? "Onbekend"}
                </td>
              ))}

            </tr>

            {finalKpiNames.map((naam) => (
              <tr
                key={naam}
                className="border-t border-context-border"
              >

                <td className="p-4">{naam}</td>

                {rankedTeams.map((rankedTeam) => {
                  const kpi = data.kpis.find(
                    (item) =>
                      item.teamId === rankedTeam.id &&
                      item.rondeId === finalRound.id &&
                      item.kpiNaam === naam
                  );

                  return (
                    <td
                      key={rankedTeam.id}
                      className="p-4"
                    >
                      {kpi?.waarde ?? "—"}
                    </td>
                  );
                })}

              </tr>
            ))}

          </tbody>

        </table>

      </div>

    </div>
  );
}
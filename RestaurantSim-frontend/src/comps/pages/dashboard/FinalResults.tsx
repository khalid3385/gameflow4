import { useState, useEffect } from "react";
import { getDashboardData, getPlayerDashboardData } from "./dashboardService";
import type { DashboardResponse } from "./dashboardTypes";
import {
  doelstellingen,
  restaurantProfielen,
} from "../../../Components/RestaurantProfielen/ProfielGegevens";

type FinalResultsProps = {
  joinCode?: string;
  teamId?: number;
};

export default function FinalResults({
  joinCode,
  teamId = 1,
}: FinalResultsProps) {
  const [data, setData] = useState<DashboardResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

 

  useEffect(() => {
  const controller = new AbortController();

  async function loadData() {
    setLoading(true);
    setError(null);

    try {
      const result = joinCode
        ? await getPlayerDashboardData(
            joinCode,
            true,
            controller.signal
          )
        : await getDashboardData(1, true);

      if (!controller.signal.aborted) {
        setData(result);
      }
    } catch {
      if (!controller.signal.aborted) {
        setError("Could not load final results.");
      }
    } finally {
      if (!controller.signal.aborted) {
        setLoading(false);
      }
    }
  }

  void loadData();

  return () => controller.abort();
}, [joinCode]);

  if (loading) {
    return <p className="p-6">Loading final results...</p>;
  }

  if (error || !data) {
    return <p className="p-6">{error || "No data available."}</p>;
  }

  // Check whether the competition has finished
  const competitionFinished =
    data.rounds.length > 0 &&
    data.rounds.every(
      (round) => round.rondeStatus === "Afgerond"
    );

  if (!competitionFinished) {
    return (
      <p className="p-6">
        De competitie is nog niet afgelopen.
      </p>
    );
  }

  // Find the final round
  const finalRound = [...data.rounds].sort(
    (a, b) => b.rondeNummer - a.rondeNummer
  )[0];

  const team = data.teams.find(
    (team) => team.id === teamId
  );

  if (!team) {
    return <p className="p-6">Team not found.</p>;
  }

  const profile = restaurantProfielen.find(
    (profile) => profile.id === team.profileNumber
  );

  const finalKPIs = data.kpis.filter(
    (kpi) =>
      kpi.teamId === teamId &&
      kpi.rondeId === finalRound.id
  );

  const rankedTeams = [...data.teams].sort(
  (a, b) => b.punten - a.punten
);

  return (
    <div className="w-full max-w-7xl mx-auto p-6 text-main-text">

      <h1 className="text-3xl font-semibold">
        Eindresultaten
      </h1>

      <p className="mt-2 text-muted-text">
        {team.name} | {profile?.naam ?? "Onbekend profiel"}
      </p>

      <p className="mt-2">
        Competitie afgerond
      </p>

      <p className="text-sm text-muted-text">
  {joinCode ? "Live session" : "Preview - dummy data"}
</p>

      {/* Final ranking */}
<h2 className="text-xl font-semibold mt-8 mb-4">
  Eindrangschikking
</h2>

<div className="bg-surface border border-context-border rounded-xl overflow-hidden">

  {rankedTeams.map((team) => (
    <div
      key={team.id}
      className="flex items-center justify-between p-4 border-b border-context-border"
    >
      <div className="flex items-center gap-4">
        <span className="text-xl font-semibold">
          #{rankedTeams.findIndex(
            (item) => item.punten === team.punten
          ) + 1}
        </span>

        <span>{team.name}</span>
      </div>

      <span className="font-semibold">
        {team.punten} punten
      </span>
    </div>
  ))}

</div>

      {/* Own team results */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        Onze eindresultaten
      </h2>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">
        {finalKPIs.map((kpi) => (
          <div
            key={kpi.id}
            className="bg-surface border border-context-border rounded-xl p-4"
          >
            <h3 className="text-sm text-muted-text">
              {kpi.kpiNaam}
            </h3>

            <p className="text-3xl font-semibold mt-2">
              {kpi.waarde}
            </p>
          </div>
        ))}
      </div>

      {/* Team comparison */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        Vergelijking met andere teams
      </h2>

      <div className="overflow-x-auto bg-surface border border-context-border rounded-xl">

        <table className="w-full text-left">

          <thead className="bg-surface-darker">
            <tr>
              <th className="p-4">KPI</th>

              {data.teams.map((team) => (
                <th key={team.id} className="p-4">
                  {team.name}
                </th>
              ))}
            </tr>
          </thead>

          <tbody>
            {doelstellingen.map((name) => (
              <tr
                key={name}
                className="border-t border-context-border"
              >
                <td className="p-4">{name}</td>

                {data.teams.map((team) => {
                  const kpi = data.kpis.find(
                    (item) =>
                      item.teamId === team.id &&
                      item.rondeId === finalRound.id &&
                      item.kpiNaam === name
                  );

                  return (
                    <td key={team.id} className="p-4">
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
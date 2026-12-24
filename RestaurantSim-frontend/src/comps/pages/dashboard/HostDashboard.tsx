import { useState, useEffect } from "react";
import { useParams } from "react-router";

import {
  getDashboardData,
  getHostDashboardData,
} from "./dashboardService";

import type { DashboardResponse } from "./dashboardTypes";

import {
  doelstellingen,
  restaurantProfielen,
} from "../../../Components/RestaurantProfielen/ProfielGegevens";

export default function HostDashboard() {
  const [data, setData] = useState<DashboardResponse | null>(null);
  const [selectedRound, setSelectedRound] = useState<number | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const { sessionId } = useParams();
  const isPreview = sessionId === undefined;
  const gameSessionId = Number(sessionId ?? 1);

  // Retrieve dashboard data
  useEffect(() => {
    async function loadData() {
      setLoading(true);
      setError(null);

      try {
        const result = isPreview
          ? await getDashboardData(gameSessionId)
          : await getHostDashboardData(gameSessionId);

        setData(result);

        const completed = result.rounds
          .filter((round) => round.rondeStatus === "Afgerond")
          .sort((a, b) => b.rondeNummer - a.rondeNummer);

        setSelectedRound(completed[0]?.id ?? null);
      } catch {
        setError("Could not load dashboard data.");
      } finally {
        setLoading(false);
      }
    }

    loadData();
  }, [gameSessionId, isPreview]);

  if (loading) {
    return <p className="p-6">Loading dashboard...</p>;
  }

  if (error || !data) {
    return <p className="p-6">{error || "No data available."}</p>;
  }

  // Retrieve round information
  const completedRounds = data.rounds
    .filter((round) => round.rondeStatus === "Afgerond")
    .sort((a, b) => a.rondeNummer - b.rondeNummer);

  const activeRound = data.rounds.find(
    (round) => round.rondeStatus === "Actief"
  );

  return (
    <div className="w-full max-w-7xl mx-auto p-6 text-main-text">

      <h1 className="text-3xl font-semibold">
        Host Dashboard
      </h1>

      <p className="text-sm text-muted-text mt-2">
        {isPreview ? "Preview - dummy data" : "Live session"}
      </p>

      {/* Competition overview */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mt-6">

        <div className="bg-surface border border-context-border rounded-xl p-5">
          <h2>Teams</h2>
          <p className="text-3xl font-semibold mt-2">
            {data.teams.length}
          </p>
        </div>

        <div className="bg-surface border border-context-border rounded-xl p-5">
          <h2>Actieve ronde</h2>
          <p className="text-3xl font-semibold mt-2">
            {activeRound?.rondeNummer ?? "—"}
          </p>
        </div>

        <div className="bg-surface border border-context-border rounded-xl p-5">
          <h2>Afgeronde rondes</h2>
          <p className="text-3xl font-semibold mt-2">
            {completedRounds.length} / {data.rounds.length}
          </p>
        </div>

      </div>

      {/* Initial KPI values */}
      {!isPreview && (
        <>
          <h2 className="text-xl font-semibold mt-8 mb-4">
            Beginwaarden per team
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
                {doelstellingen.map((naam) => (
                  <tr key={naam} className="border-t border-context-border">
                    <td className="p-4">{naam}</td>

                    {data.teams.map((team) => {
                      const resultaat = data.profielWaarden?.find(
                      
                        (p) =>
                          p.teamId === team.id &&
                          p.kpiNaam === naam
                      );

                      return (
                        <td key={team.id} className="p-4">
                          {resultaat?.beginwaarde ?? "—"}
                        </td>
                      );
                    })}
                  </tr>
                ))}
              </tbody>

            </table>
          </div>
        </>
      )}

      {/* Round selection */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        Selecteer ronde
      </h2>

      <div className="flex flex-wrap gap-3">
        {completedRounds.map((round) => (
          <button
            key={round.id}
            onClick={() => setSelectedRound(round.id)}
            className={`px-5 py-2 rounded-lg border cursor-pointer ${
              selectedRound === round.id
                ? "bg-primary text-primary-text border-primary"
                : "bg-surface border-context-border"
            }`}
          >
            Ronde {round.rondeNummer}
          </button>
        ))}
      </div>

      {/* Team comparison */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        Teamvergelijking
      </h2>

      {selectedRound === null ? (
        <p>Er zijn nog geen afgeronde rondes.</p>
      ) : (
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
              <tr className="border-t border-context-border">
                <td className="p-4">Restaurantprofiel</td>

                {data.teams.map((team) => (
                  <td key={team.id} className="p-4">
                    {restaurantProfielen.find(
                      (profile) => profile.id === team.profileNumber
                    )?.naam ?? "Onbekend"}
                  </td>
                ))}
              </tr>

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
                        item.rondeId === selectedRound &&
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
      )}

    </div>
  );
}
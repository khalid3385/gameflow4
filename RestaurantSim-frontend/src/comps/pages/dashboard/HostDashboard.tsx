import { useState, useEffect } from "react";
import { useParams } from "react-router";
import { useHostSession } from "../../util/useHostSession";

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
  const { sessionId } = useParams();

  useHostSession(
    sessionId ? Number(sessionId) : null,
  );

  return (
    <HostDashboardContent
      key={sessionId ?? "preview"}
      sessionId={sessionId}
    />
  );
}

function HostDashboardContent({
  sessionId,
}: {
  sessionId: string | undefined;
}) {
  const [data, setData] = useState<DashboardResponse | null>(null);
  const [selectedRound, setSelectedRound] = useState<number | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Selected team for KPI history.
  const [historyTeamId, setHistoryTeamId] =
    useState<number | null>(null);

  const isPreview = sessionId === undefined;
  const gameSessionId = Number(sessionId ?? 1);

  // Retrieve and automatically refresh dashboard data.
  useEffect(() => {
    let cancelled = false;
    let requesting = false;
    let latestRoundId: number | null = null;

    async function loadData() {
      if (cancelled || requesting) return;

      requesting = true;

      try {
        const result = isPreview
          ? await getDashboardData(gameSessionId)
          : await getHostDashboardData(gameSessionId);

        if (cancelled) return;

        setData(result);
        setError(null);

        const completed = result.rounds
          .filter((round) => round.rondeStatus === "Afgerond")
          .sort((a, b) => b.rondeNummer - a.rondeNummer);

        const previousLatest = latestRoundId;
        const newLatest = completed[0]?.id ?? null;

        latestRoundId = newLatest;

        setSelectedRound((current) => {
          if (
            current === null ||
            current === previousLatest ||
            !completed.some((round) => round.id === current)
          ) {
            return newLatest;
          }

          return current;
        });
      } catch {
        if (!cancelled) {
          setError("Could not load dashboard data.");
        }
      } finally {
        requesting = false;

        if (!cancelled) {
          setLoading(false);
        }
      }
    }

    void loadData();

    const interval = !isPreview
      ? window.setInterval(loadData, 5000)
      : undefined;

    return () => {
      cancelled = true;
      window.clearInterval(interval);
    };
  }, [gameSessionId, isPreview]);

  // Loading and error handling.
  if (loading) {
    return <p className="p-6">Loading dashboard...</p>;
  }

  if (!data) {
    return (
      <p className="p-6">
        {error || "No data available."}
      </p>
    );
  }

  // Retrieve completed rounds.
  const completedRounds = data.rounds
    .filter((round) => round.rondeStatus === "Afgerond")
    .sort((a, b) => a.rondeNummer - b.rondeNummer);

  // Retrieve the currently active round.
  const activeRound = data.rounds.find(
    (round) => round.rondeStatus === "Actief"
  );

  // Retrieve the selected team for KPI history.
  const historyTeam =
    data.teams.find((team) => team.id === historyTeamId)
    ?? data.teams[0];

  return (
    <div className="w-full max-w-7xl mx-auto p-6 text-main-text">

      {/* Dashboard header */}
      <h1 className="text-3xl font-semibold">
        Host Dashboard
      </h1>

      <p className="text-sm text-muted-text mt-2">
        {isPreview
          ? "Preview - dummy data"
          : "Live sessie — automatische update elke 5 seconden"}
      </p>

      {error && (
        <p role="alert" className="text-red-600 mt-2">
          Vernieuwen mislukt. De laatst opgehaalde gegevens
          worden getoond.
        </p>
      )}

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
                  <tr
                    key={naam}
                    className="border-t border-context-border"
                  >
                    <td className="p-4">{naam}</td>

                    {data.teams.map((team) => {
                      const resultaat = data.profielWaarden?.find(
                        (item) =>
                          item.teamId === team.id &&
                          item.kpiNaam === naam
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

      {/* Team KPI history */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        KPI geschiedenis per team
      </h2>

      {!historyTeam ? (
        <p>Er zijn nog geen teams beschikbaar.</p>
      ) : (
        <>
          {/* Select a team */}
          <div className="mb-4">

            <label
              htmlFor="historyTeam"
              className="block mb-2"
            >
              Selecteer team
            </label>

            <select
              id="historyTeam"
              value={historyTeam.id}
              onChange={(event) =>
                setHistoryTeamId(Number(event.target.value))
              }
              className="bg-surface border border-context-border rounded-lg px-4 py-2"
            >

              {data.teams.map((team) => (
                <option key={team.id} value={team.id}>
                  {team.name}
                </option>
              ))}

            </select>

          </div>

          {/* Display the selected team's history */}
          <div className="overflow-x-auto bg-surface border border-context-border rounded-xl">

            <table className="w-full text-left">

              <thead className="bg-surface-darker">
                <tr>
                  <th className="p-4">KPI</th>

                  {!isPreview && (
                    <th className="p-4">Beginwaarde</th>
                  )}

                  {completedRounds.map((round) => (
                    <th key={round.id} className="p-4">
                      Ronde {round.rondeNummer}
                    </th>
                  ))}

                </tr>
              </thead>

              <tbody>

                {doelstellingen.map((naam) => {
                  const beginwaarde = data.profielWaarden?.find(
                    (item) =>
                      item.teamId === historyTeam.id &&
                      item.kpiNaam === naam
                  );

                  return (
                    <tr
                      key={naam}
                      className="border-t border-context-border"
                    >
                      <td className="p-4">{naam}</td>

                      {!isPreview && (
                        <td className="p-4">
                          {beginwaarde?.beginwaarde ?? "—"}
                        </td>
                      )}

                      {completedRounds.map((round) => {
                        const resultaat = data.kpis.find(
                          (item) =>
                            item.teamId === historyTeam.id &&
                            item.rondeId === round.id &&
                            item.kpiNaam === naam
                        );

                        return (
                          <td key={round.id} className="p-4">
                            {resultaat?.waarde ?? "—"}
                          </td>
                        );
                      })}

                    </tr>
                  );
                })}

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
            type="button"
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

              {/* Restaurant profiles */}
              <tr className="border-t border-context-border">

                <td className="p-4">Restaurantprofiel</td>

                {data.teams.map((team) => (
                  <td key={team.id} className="p-4">
                    {restaurantProfielen.find(
                      (profile) =>
                        profile.id === team.profileNumber
                    )?.naam ?? "Onbekend"}
                  </td>
                ))}

              </tr>

              {/* Compare KPIs for the selected round */}
              {doelstellingen.map((naam) => (
                <tr
                  key={naam}
                  className="border-t border-context-border"
                >
                  <td className="p-4">{naam}</td>

                  {data.teams.map((team) => {
                    const kpi = data.kpis.find(
                      (item) =>
                        item.teamId === team.id &&
                        item.rondeId === selectedRound &&
                        item.kpiNaam === naam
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
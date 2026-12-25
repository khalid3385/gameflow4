import { useState, useEffect } from "react";

import {
  getDashboardData,
  getPlayerDashboardData,
} from "./dashboardService";

import type { DashboardResponse } from "./dashboardTypes";

import {
  restaurantProfielen,
} from "../../../Components/RestaurantProfielen/ProfielGegevens";

type DashboardProps = {
  joinCode?: string;
  teamId?: number;
};

export default function Dashboard({
  joinCode,
  teamId = 1,
}: DashboardProps) {
  return (
    <DashboardContent
      key={JSON.stringify([joinCode, teamId])}
      joinCode={joinCode}
      teamId={teamId}
    />
  );
}

function DashboardContent({
  joinCode,
  teamId,
}: {
  joinCode: string | undefined;
  teamId: number;
}) {
  const [data, setData] = useState<DashboardResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [selectedRound, setSelectedRound] =
    useState<number | null>(null);

  // Retrieve and automatically refresh dashboard data.
  useEffect(() => {
    const controller = new AbortController();

    let requesting = false;
    let latestRoundId: number | null = null;

    async function loadData() {
      if (requesting || controller.signal.aborted) return;

      requesting = true;

      try {
        const result = joinCode
          ? await getPlayerDashboardData(
              joinCode,
              false,
              controller.signal
            )
          : await getDashboardData(1);

        if (controller.signal.aborted) return;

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
        if (!controller.signal.aborted) {
          setError("Could not load dashboard data.");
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

  // Loading and error handling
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

  // Find the current team.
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

  // Retrieve completed rounds.
  const completedRounds = data.rounds
    .filter((round) => round.rondeStatus === "Afgerond")
    .sort((a, b) => a.rondeNummer - b.rondeNummer);

  // Retrieve the selected round.
  const currentRound = completedRounds.find(
    (round) => round.id === selectedRound
  );

  // Retrieve the previous round.
  const previousRound = completedRounds.find(
    (round) =>
      round.rondeNummer ===
      (currentRound?.rondeNummer ?? 0) - 1
  );

  // Retrieve KPI results from the selected round.
  const currentKPIs = data.kpis.filter(
    (kpi) =>
      kpi.teamId === teamId &&
      kpi.rondeId === selectedRound
  );

  // Retrieve KPI results from the previous round.
  const previousKPIs = data.kpis.filter(
    (kpi) =>
      kpi.teamId === teamId &&
      kpi.rondeId === previousRound?.id
  );

  // Retrieve saved starting values for this team.
  const teamProfileValues = (data.profielWaarden ?? []).filter(
    (item) => item.teamId === teamId
  );

  // Retrieve IDs of completed rounds.
  const completedRoundIds = new Set(
    completedRounds.map((round) => round.id)
  );

  // Retrieve all KPI names from saved values and completed rounds.
  const historyKpiNames = [
    ...new Set([
      ...teamProfileValues.map((item) => item.kpiNaam),

      ...data.kpis
        .filter(
          (item) =>
            item.teamId === teamId &&
            completedRoundIds.has(item.rondeId)
        )
        .map((item) => item.kpiNaam),
    ]),
  ];

  // Retrieve selected goals.
  const selectedGoals = data.goals.filter(
    (goal) =>
      goal.teamId === teamId &&
      goal.isChosen
  );

  // Retrieve decisions for the selected round.
  const currentDecisions = data.decisions.filter(
    (decision) =>
      decision.teamId === teamId &&
      decision.rondeId === selectedRound
  );

  // Retrieve the event for the selected round.
  const currentEvent = data.events.find(
    (event) => event.id === currentRound?.eventId
  );

  // Retrieve feedback for the selected round.
  const currentFeedback = data.feedback.filter(
    (feedback) =>
      feedback.teamId === teamId &&
      feedback.rondeId === selectedRound
  );

  return (
    <div className="w-full max-w-7xl mx-auto p-6 text-main-text">

      {/* Dashboard header */}
      <h1 className="text-3xl font-semibold">
        Restaurant Dashboard
      </h1>

      <p className="text-muted-text mt-2">
        {team.name} | {profile?.naam ?? "Onbekend profiel"}
      </p>

      <p className="text-sm text-muted-text">
        {joinCode
          ? "Live sessie — automatische update elke 5 seconden"
          : "Preview - dummy data"}
      </p>

      {error && (
        <p role="alert" className="text-red-600 mt-2">
          Vernieuwen mislukt. De laatst opgehaalde gegevens
          worden getoond.
        </p>
      )}

      {/* Saved starting values */}
      {joinCode && (
        <>
          <h2 className="text-xl font-semibold mt-8 mb-4">
            Onze beginwaarden
          </h2>

          {teamProfileValues.length === 0 && (
            <p>Er zijn nog geen profielwaarden opgeslagen.</p>
          )}

          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">

            {teamProfileValues.map((item) => (
              <div
                key={item.id}
                className="bg-surface border border-context-border rounded-xl p-4"
              >
                <h3 className="text-sm text-muted-text">
                  {item.kpiNaam}
                </h3>

                <p className="text-3xl font-semibold mt-2">
                  {item.beginwaarde}
                </p>

                {item.isGekozen && (
                  <p className="text-sm text-green-600 mt-2">
                    Gekozen doelstelling
                  </p>
                )}
              </div>
            ))}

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
                : "bg-surface border-context-border hover:bg-surface-hover"
            }`}
          >
            Ronde {round.rondeNummer}
          </button>
        ))}

      </div>

      {/* KPI overview */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        {currentRound
          ? `KPI overzicht - Ronde ${currentRound.rondeNummer}`
          : "Nog geen afgeronde rondes"}
      </h2>

      {currentKPIs.length === 0 && (
        <p>Geen resultaten beschikbaar.</p>
      )}

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">

        {currentKPIs.map((kpi) => {
          const previousKPI = previousKPIs.find(
            (previous) =>
              previous.kpiNaam === kpi.kpiNaam
          );

          const difference = previousKPI
            ? kpi.waarde - previousKPI.waarde
            : null;

          return (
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

              <p className="text-sm mt-2">
                {difference === null
                  ? "Geen vorige resultaten"
                  : `${difference > 0 ? "+" : ""}${difference} punten t.o.v. vorige ronde`}
              </p>
            </div>
          );
        })}

      </div>

      {/* KPI history */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        KPI geschiedenis
      </h2>

      {historyKpiNames.length === 0 ? (
        <p>Er zijn nog geen KPI-gegevens beschikbaar.</p>
      ) : (
        <div className="overflow-x-auto bg-surface border border-context-border rounded-xl">

          <table className="w-full text-left">

            <thead className="bg-surface-darker">
              <tr>
                <th className="p-4">KPI</th>

                {joinCode && (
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

              {historyKpiNames.map((naam) => {
                const beginwaarde = teamProfileValues.find(
                  (item) => item.kpiNaam === naam
                );

                return (
                  <tr
                    key={naam}
                    className="border-t border-context-border"
                  >
                    <td className="p-4">
                      {naam}
                    </td>

                    {joinCode && (
                      <td className="p-4">
                        {beginwaarde?.beginwaarde ?? "—"}
                      </td>
                    )}

                    {completedRounds.map((round) => {
                      const result = data.kpis.find(
                        (item) =>
                          item.teamId === teamId &&
                          item.rondeId === round.id &&
                          item.kpiNaam === naam
                      );

                      return (
                        <td key={round.id} className="p-4">
                          {result?.waarde ?? "—"}
                        </td>
                      );
                    })}

                  </tr>
                );
              })}

            </tbody>

          </table>

        </div>
      )}

      {/* Selected goals */}
      <h2 className="text-xl font-semibold mt-8 mb-4">
        Onze doelstellingen
      </h2>

      {selectedGoals.length === 0 && (
        <p className="text-muted-text">
          Er zijn nog geen aanvullende doelstellingen beschikbaar.
        </p>
      )}

      <div className="grid grid-cols-1 md:grid-cols-3 gap-4">

        {selectedGoals.map((goal) => {
          const kpi = currentKPIs.find(
            (kpi) => kpi.kpiNaam === goal.description
          );

          return (
            <div
              key={goal.id}
              className="bg-surface border border-context-border rounded-xl p-4"
            >
              <h3 className="font-semibold">
                {goal.description}
              </h3>

              <p className="text-2xl mt-2">
                {kpi?.waarde ?? "—"}
              </p>

              <p className="text-sm text-muted-text">
                Streefwaarde: {goal.targetValue ?? "—"}
              </p>
            </div>
          );
        })}

      </div>

      {/* Decisions, events and feedback */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-4 mt-8">

        {/* Decisions */}
        <section className="bg-surface border border-context-border rounded-xl p-5">

          <h2 className="text-xl font-semibold mb-4">
            Beslissingen
          </h2>

          {currentDecisions.length === 0 && (
            <p className="text-muted-text">
              Geen beslissingen beschikbaar.
            </p>
          )}

          {currentDecisions.map((decision) => (
            <div
              key={decision.id}
              className="border-b border-context-border py-3"
            >
              <h3 className="font-semibold">
                {decision.aspect}
              </h3>

              <p className="text-sm mt-1">
                {decision.keuze}
              </p>
            </div>
          ))}

        </section>

        {/* Event */}
        <section className="bg-surface border border-context-border rounded-xl p-5">

          <h2 className="text-xl font-semibold mb-4">
            Event
          </h2>

          {currentEvent ? (
            <div>
              <h3 className="font-semibold text-primary">
                {currentEvent.naam}
              </h3>

              <p className="text-sm mt-2">
                {currentEvent.beschrijving}
              </p>

              <p className="text-sm mt-3">
                <strong>Effect: </strong>
                {currentEvent.effect}
              </p>
            </div>
          ) : (
            <p className="text-muted-text">
              Geen event in deze ronde.
            </p>
          )}

        </section>

        {/* Feedback */}
        <section className="bg-surface border border-context-border rounded-xl p-5">

          <h2 className="text-xl font-semibold mb-4">
            Feedback
          </h2>

          {currentFeedback.length === 0 && (
            <p className="text-muted-text">
              Geen feedback beschikbaar.
            </p>
          )}

          {currentFeedback.map((feedback) => (
            <p
              key={feedback.id}
              className="text-sm mb-3"
            >
              {feedback.feedbackTekst}
            </p>
          ))}

        </section>

      </div>

    </div>
  );
}
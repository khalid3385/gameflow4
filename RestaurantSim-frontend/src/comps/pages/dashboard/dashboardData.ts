import type { DashboardResponse } from "./dashboardTypes";

import {
  doelstellingen,
} from "../../../Components/RestaurantProfielen/ProfielGegevens";

export const dummyDashboardData: DashboardResponse = {
  gameSessionId: 1,
  profielWaarden: [],

  // Teams
  teams: [
    {
      id: 1,
      gameSessionId: 1,
      name: "Team A",
      profileNumber: 1,
      strategie: "Focus op klanttevredenheid",
      punten: 80,
    },
    {
      id: 2,
      gameSessionId: 1,
      name: "Team B",
      profileNumber: 2,
      strategie: "Focus op voedselkwaliteit",
      punten: 75,
    },
  ],

  // Rounds
  rounds: [
    {
      id: 1,
      gameSessionId: 1,
      rondeNummer: 1,
      rondeStatus: "Afgerond",
      eventId: null,
    },
    {
      id: 2,
      gameSessionId: 1,
      rondeNummer: 2,
      rondeStatus: "Afgerond",
      eventId: 1,
    },
    {
      id: 3,
      gameSessionId: 1,
      rondeNummer: 3,
      rondeStatus: "Afgerond",
      eventId: null,
    },
    {
      id: 4,
      gameSessionId: 1,
      rondeNummer: 4,
      rondeStatus: "Actief",
      eventId: null,
    },
    {
      id: 5,
      gameSessionId: 1,
      rondeNummer: 5,
      rondeStatus: "Gepland",
      eventId: null,
    },
    {
      id: 6,
      gameSessionId: 1,
      rondeNummer: 6,
      rondeStatus: "Gepland",
      eventId: null,
    },
  ],

  // KPI results per team and round
  kpis: [
    ...[18, 16, 14, 12, 12, 10, 8, 5, 3, 2].map(
      (waarde, index) => ({
        id: index + 1,
        kpiNaam: doelstellingen[index],
        waarde: waarde,
        teamId: 1,
        rondeId: 1,
      })
    ),

    ...[20, 17, 16, 14, 11, 10, 9, 6, 4, 3].map(
      (waarde, index) => ({
        id: index + 11,
        kpiNaam: doelstellingen[index],
        waarde: waarde,
        teamId: 1,
        rondeId: 2,
      })
    ),

    ...[23, 15, 19, 17, 12, 11, 10, 7, 5, 2].map(
      (waarde, index) => ({
        id: index + 21,
        kpiNaam: doelstellingen[index],
        waarde: waarde,
        teamId: 1,
        rondeId: 3,
      })
    ),

    ...[16, 6, 20, 23, 17, 8, 6, 7, 14, 3].map(
      (waarde, index) => ({
        id: index + 31,
        kpiNaam: doelstellingen[index],
        waarde: waarde,
        teamId: 2,
        rondeId: 3,
      })
    ),
  ],

  // Selected goals
  goals: [
    {
      id: 1,
      teamId: 1,
      description: "Winst",
      isChosen: true,
      targetValue: 25,
    },
    {
      id: 2,
      teamId: 1,
      description: "Klanttevredenheid",
      isChosen: true,
      targetValue: 21,
    },
    {
      id: 3,
      teamId: 1,
      description: "Voedselkwaliteit",
      isChosen: true,
      targetValue: 19,
    },
  ],

  // Decisions
  decisions: [
    {
      id: 1,
      aspect: "Marketing",
      keuze: "Meer investeren in reclame",
      rondeId: 2,
      teamId: 1,
    },
    {
      id: 2,
      aspect: "Personeel",
      keuze: "Extra personeel inzetten",
      rondeId: 2,
      teamId: 1,
    },
    {
      id: 3,
      aspect: "Keuken",
      keuze: "Investeren in betere ingrediënten",
      rondeId: 3,
      teamId: 1,
    },
  ],

  // Events
  events: [
    {
      id: 1,
      naam: "Prijsstijging ingrediënten",
      beschrijving: "De inkoopprijzen zijn gestegen.",
      effect: "Hogere kosten voor restaurants.",
      gameSessionId: 1,
    },
  ],

  // Feedback
  feedback: [
    {
      id: 1,
      feedbackTekst:
        "De investering in marketing heeft de klanttevredenheid verbeterd.",
      teamId: 1,
      rondeId: 2,
    },
    {
      id: 2,
      feedbackTekst:
        "De voedselkwaliteit is verbeterd door betere ingrediënten.",
      teamId: 1,
      rondeId: 3,
    },
  ],
};


export const finishedDashboardData: DashboardResponse = {
  ...dummyDashboardData,

  rounds: dummyDashboardData.rounds
    .filter((round) => round.rondeNummer <= 3)
    .map((round) => ({
      ...round,
      rondeStatus: "Afgerond",
    })),
};
export type DashboardTeam = {
  id: number;
  gameSessionId: number;
  name: string;
  profileNumber: number;
  strategie: string;
  punten: number;
};

export type DashboardRound = {
  id: number;
  gameSessionId: number;
  rondeNummer: number;
  rondeStatus: string;
  eventId: number | null;
};

export type DashboardKPI = {
  id: number;
  kpiNaam: string;
  waarde: number;
  teamId: number;
  rondeId: number;
};

export type DashboardGoal = {
  id: number;
  teamId: number;
  description: string;
  isChosen: boolean;
  targetValue?: number;
  points?: number;
};

export type DashboardDecision = {
  id: number;
  aspect: string;
  keuze: string;
  rondeId: number;
  teamId: number;
};

export type DashboardEvent = {
  id: number;
  naam: string;
  beschrijving: string;
  effect: string;
  gameSessionId: number;
};

export type DashboardFeedback = {
  id: number;
  feedbackTekst: string;
  teamId: number;
  rondeId: number;
};

export type DashboardProfielWaarde = {
  id: number;
  teamId: number;
  kpiNaam: string;
  beginwaarde: number;
  isGekozen: boolean;
};

export type DashboardResponse = {
  gameSessionId: number;
  teams: DashboardTeam[];
  rounds: DashboardRound[];
  kpis: DashboardKPI[];
  goals: DashboardGoal[];
  decisions: DashboardDecision[];
  events: DashboardEvent[];
  feedback: DashboardFeedback[];
  profielWaarden: DashboardProfielWaarde[];
};
import { useEffect, useState } from "react";

import "./RestaurantProfielen.css";

import {
  doelstellingen,
  restaurantProfielen,
} from "./ProfielGegevens";

import DoelstellingenKeuze from "./DoelstellingenKeuze";
import WaardenTabel from "./WaardenTabel";

import {
  getTeamKpiObjectives,
  lookupTeam,
  saveTeamKpiObjectives,
  type TeamKpiObjectiveResult,
  type TeamLookup,
} from "../../api/teams";

import { readTabValue } from "../../comps/util/tabStorage";

const JOIN_CODE_KEY = "restauflow.joinCode";

export default function RestaurantProfielen() {
  const [team, setTeam] = useState<TeamLookup | null>(null);
  const [gekozenDoelstellingen, setGekozenDoelstellingen] =
    useState<number[]>([]);
  const [resultaat, setResultaat] =
    useState<TeamKpiObjectiveResult | null>(null);

  const [laden, setLaden] = useState(true);
  const [opslaan, setOpslaan] = useState(false);
  const [foutmelding, setFoutmelding] = useState("");
  const [succesmelding, setSuccesmelding] = useState("");

  useEffect(() => {
    const controller = new AbortController();

    async function laadTeamEnDoelstellingen() {
      try {
        const joinCode = readTabValue(JOIN_CODE_KEY);

        if (!joinCode) {
          throw new Error(
            "Geen teamcode gevonden. Ga terug naar het scherm waar je je team hebt geopend.",
          );
        }

        // Haal het team op via de bestaande team-API.
        const teamResponse = await lookupTeam(
          joinCode,
          controller.signal,
        );

        if (!teamResponse.ok) {
          throw new Error(
            "Het team kon niet worden gevonden. Controleer de teamcode.",
          );
        }

        const teamGegevens: TeamLookup =
          await teamResponse.json();

        if (controller.signal.aborted) return;

        setTeam(teamGegevens);

        // Haal eventueel eerder opgeslagen KPI-keuzes op.
        const opgeslagenResultaat =
          await getTeamKpiObjectives(
            joinCode,
            controller.signal,
          );

        if (controller.signal.aborted) return;

        if (opgeslagenResultaat) {
          setResultaat(opgeslagenResultaat);

          setGekozenDoelstellingen(
            opgeslagenResultaat.doelstellingen
              .filter((doel) => doel.gekozen)
              .map((doel) => doel.index),
          );
        }
      } catch (error) {
        if (controller.signal.aborted) return;

        setFoutmelding(
          error instanceof Error
            ? error.message
            : "Er is iets misgegaan bij het ophalen van de teamgegevens.",
        );
      } finally {
        if (!controller.signal.aborted) {
          setLaden(false);
        }
      }
    }

    void laadTeamEnDoelstellingen();

    return () => controller.abort();
  }, []);

  const geselecteerdProfiel = team
    ? restaurantProfielen.find(
        (profiel) => profiel.id === team.profileNumber,
      )
    : undefined;

  function wisselDoelstelling(index: number) {
    setGekozenDoelstellingen((huidigeKeuze) => {
      if (huidigeKeuze.includes(index)) {
        return huidigeKeuze.filter(
          (gekozenIndex) => gekozenIndex !== index,
        );
      }

      if (huidigeKeuze.length >= 3) {
        return huidigeKeuze;
      }

      return [...huidigeKeuze, index];
    });

    // Het vorige resultaat hoort bij de vorige selectie.
    setResultaat(null);
    setFoutmelding("");
    setSuccesmelding("");
  }

  async function slaDoelstellingenOp() {
    if (!team) return;

    if (gekozenDoelstellingen.length !== 3) {
      setFoutmelding(
        "Selecteer precies drie doelstellingen.",
      );
      return;
    }

    setOpslaan(true);
    setFoutmelding("");
    setSuccesmelding("");

    try {
      const nieuwResultaat =
        await saveTeamKpiObjectives(
          team.joinCode,
          gekozenDoelstellingen,
        );

      setResultaat(nieuwResultaat);

      setGekozenDoelstellingen(
        nieuwResultaat.doelstellingen
          .filter((doel) => doel.gekozen)
          .map((doel) => doel.index),
      );

      setSuccesmelding(
        "De drie KPI-doelstellingen zijn succesvol opgeslagen.",
      );
    } catch (error) {
      setFoutmelding(
        error instanceof Error
          ? error.message
          : "De doelstellingen konden niet worden opgeslagen.",
      );
    } finally {
      setOpslaan(false);
    }
  }

  if (laden) {
    return (
      <section className="restaurant-profiles">
        <p role="status">
          Teamgegevens en doelstellingen laden...
        </p>
      </section>
    );
  }

  if (foutmelding && !team) {
    return (
      <section className="restaurant-profiles">
        <p className="calculation-error" role="alert">
          {foutmelding}
        </p>
      </section>
    );
  }

  if (!team || !geselecteerdProfiel) {
    return (
      <section className="restaurant-profiles">
        <p className="calculation-error" role="alert">
          Het restaurantprofiel van dit team kon niet worden gevonden.
        </p>
      </section>
    );
  }

  // De oorspronkelijke profielwaarden worden alleen gebruikt
  // om het startgewicht te tonen. De backend berekent de nieuwe gewichten.
  const beginWaarden = geselecteerdProfiel.waarden;

  const resultaatDoelstellingen =
    resultaat?.doelstellingen ?? [];

  const resultaatNamen =
    resultaatDoelstellingen.length === 10
      ? resultaatDoelstellingen.map((doel) => doel.naam)
      : doelstellingen;

  const nieuweWaarden =
    resultaatDoelstellingen.length === 10
      ? resultaatDoelstellingen.map((doel) => doel.gewicht)
      : undefined;

  return (
    <section className="restaurant-profiles">
      <h2>Restaurantprofiel en doelstellingen</h2>

      <div className="team-profile-info">
        <p>
          Team: <strong>{team.name}</strong>
        </p>

        <p>
          Restaurantprofiel:{" "}
          <strong>{resultaat?.profielNaam ?? geselecteerdProfiel.naam}</strong>
        </p>

        <p>
          Teamcode: <strong>{team.joinCode}</strong>
        </p>
      </div>

      <hr />

      <h3>Startgewichten</h3>

      <p>
        Dit zijn de oorspronkelijke gewichten van het
        restaurantprofiel. Selecteer daarna precies drie
        doelstellingen.
      </p>

      <WaardenTabel
        doelstellingen={doelstellingen}
        beginWaarden={beginWaarden}
      />

      <hr />

      <DoelstellingenKeuze
        doelstellingen={doelstellingen}
        beginWaarden={beginWaarden}
        gekozenDoelstellingen={gekozenDoelstellingen}
        bijDoelstellingKeuze={wisselDoelstelling}
        uitgeschakeld={opslaan}
      />

      <button
        type="button"
        className="save-kpi-button"
        disabled={
          gekozenDoelstellingen.length !== 3 || opslaan
        }
        onClick={slaDoelstellingenOp}
      >
        {opslaan
          ? "Doelstellingen opslaan..."
          : "Doelstellingen opslaan"}
      </button>

      {foutmelding && (
        <p className="calculation-error" role="alert">
          {foutmelding}
        </p>
      )}

      {succesmelding && (
        <p className="kpi-success" role="status">
          {succesmelding}
        </p>
      )}

      {resultaat && nieuweWaarden && (
        <div className="calculation-result">
          <hr />

          <h2>Nieuwe puntenverdeling</h2>

          <p className="calculation-note">
            De backend heeft de drie gekozen doelstellingen
            elk 7 punten extra gegeven. De overige
            doelstellingen leveren samen 21 punten in.
          </p>

          <WaardenTabel
            doelstellingen={resultaatNamen}
            beginWaarden={beginWaarden}
            nieuweWaarden={nieuweWaarden}
            gekozenDoelstellingen={gekozenDoelstellingen}
          />
        </div>
      )}
    </section>
  );
}

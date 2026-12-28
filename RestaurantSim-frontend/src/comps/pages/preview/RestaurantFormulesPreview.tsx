import { useState } from "react";
import type { FormEvent } from "react";

// TEMPORARY: Example restaurant settings for the preview.
const initialValues = {
  chefAantal: 2,
  chefKwaliteit: 8,
  apparatuurKwaliteit: 6,
  ingredientenKwaliteit: 7,
  ingredientenHoeveelheid: 500,
  obersAantal: 3,
  obersKwaliteit: 9,
  advertenties: 100,
  kortingPercentage: 10,
  events: 200,
  salesStaffSalaris: 1000,
  gemiddeldePrijs: 25,
  trainingsbudget: 1000,
  personeelsvoorzieningen: 500,
  personeelZorg: 200,
};

const groups = [
  {
    title: "Keuken",
    fields: [
      { name: "chefAantal", label: "Aantal chefs", max: 100 },
      { name: "chefKwaliteit", label: "Chefkwaliteit", max: 10 },
      { name: "apparatuurKwaliteit", label: "Apparatuurkwaliteit", max: 10 },
      { name: "ingredientenKwaliteit", label: "Ingrediëntenkwaliteit", max: 10 },
      { name: "ingredientenHoeveelheid", label: "Ingrediëntenbudget", max: 100000 },
    ],
  },
  {
    title: "Vloer",
    fields: [
      { name: "obersAantal", label: "Aantal obers", max: 100 },
      { name: "obersKwaliteit", label: "Oberskwaliteit", max: 10 },
    ],
  },
  {
    title: "Sales",
    fields: [
      { name: "advertenties", label: "Advertentiebudget", max: 100000 },
      { name: "kortingPercentage", label: "Korting (%)", max: 100 },
      { name: "events", label: "Eventbudget", max: 100000 },
      { name: "salesStaffSalaris", label: "Salespersoneel salaris", max: 100000 },
      { name: "gemiddeldePrijs", label: "Gemiddelde prijs", max: 1000 },
    ],
  },
  {
    title: "HR",
    fields: [
      { name: "trainingsbudget", label: "Trainingsbudget", max: 100000 },
      { name: "personeelsvoorzieningen", label: "Personeelsvoorzieningen", max: 100000 },
      { name: "personeelZorg", label: "Personeelszorg", max: 100000 },
    ],
  },
] as const;

const resultLabels: Record<string, string> = {
  chefTevredenheid: "Cheftevredenheid (%)",
  obersTevredenheid: "Oberstevredenheid (%)",
  salesStaffTevredenheid: "Salespersoneel tevredenheid (%)",
  klantTevredenheid: "Klanttevredenheid (%)",
  hygiene: "Hygiëne (%)",
  aantalKlanten: "Aantal klanten",
  capaciteit: "Capaciteit",
  totaleKosten: "Totale kosten (€)",
  totaleInkomsten: "Totale inkomsten (€)",
  salarisKosten: "Salariskosten (€)",
};

export default function RestaurantFormulesPreview() {
  const [values, setValues] = useState(initialValues);
  const [result, setResult] = useState<Record<string, number> | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  async function handleBereken(event: FormEvent) {
    event.preventDefault();

    setLoading(true);
    setError("");
    setResult(null);

    const request = {
      keuken: {
        chefAantal: values.chefAantal,
        chefKwaliteit: values.chefKwaliteit,
        apparatuurKwaliteit: values.apparatuurKwaliteit,
        ingredientenKwaliteit: values.ingredientenKwaliteit,
        ingredientenHoeveelheid: values.ingredientenHoeveelheid,
      },
      vloer: {
        obersAantal: values.obersAantal,
        obersKwaliteit: values.obersKwaliteit,
      },
      sales: {
        advertenties: values.advertenties,
        kortingPercentage: values.kortingPercentage,
        events: values.events,
        salesStaffSalaris: values.salesStaffSalaris,
        gemiddeldePrijs: values.gemiddeldePrijs,
      },
      hr: {
        trainingsbudget: values.trainingsbudget,
        personeelsvoorzieningen: values.personeelsvoorzieningen,
        personeelZorg: values.personeelZorg,
      },
    };

    try {
      // TEMPORARY: Development-only backend endpoint.
      const response = await fetch("/api/preview/restaurant-formules", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
        },
        body: JSON.stringify(request),
      });

      if (!response.ok) {
        throw new Error("Berekening mislukt.");
      }

      setResult(await response.json());
    } catch {
      setError("De berekening kon niet worden uitgevoerd.");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="w-full max-w-7xl mx-auto p-6 text-main-text">
      <h1 className="text-3xl font-semibold">
        Restaurant Formules Preview
      </h1>

      <p className="text-muted-text mt-2">
        Tijdelijke formules — echte backendberekeningen
      </p>

      <form onSubmit={handleBereken}>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4 mt-6">
          {groups.map((group) => (
            <section
              key={group.title}
              className="bg-surface border border-context-border rounded-xl p-5"
            >
              <h2 className="text-xl font-semibold mb-4">
                {group.title}
              </h2>

              {group.fields.map((field) => (
                <label key={field.name} className="block mb-3">
                  <span>{field.label}</span>

                  <input
                    type="number"
                    min={0}
                    max={field.max}
                    required
                    value={values[field.name]}
                    onChange={(event) =>
                      setValues((previous) => ({
                        ...previous,
                        [field.name]: Number(event.target.value),
                      }))
                    }
                    className="w-full border border-context-border rounded-lg p-2 mt-1 bg-page"
                  />
                </label>
              ))}
            </section>
          ))}
        </div>

        <div className="flex flex-wrap gap-3 mt-6">
          <button
            type="submit"
            disabled={loading}
            className="bg-primary text-primary-text px-6 py-3 rounded-lg cursor-pointer disabled:opacity-50"
          >
            {loading ? "Berekenen..." : "Berekenen"}
          </button>

          <button
            type="button"
            onClick={() => {
              setValues(initialValues);
              setResult(null);
              setError("");
            }}
            disabled={loading}
            className="bg-surface border border-context-border px-6 py-3 rounded-lg"
          >
            Reset
          </button>
        </div>
      </form>

      {error && (
        <p role="alert" className="mt-4 text-red-700">{error}</p>
      )}

      {result && (
        <section className="mt-8">
          <h2 className="text-xl font-semibold mb-4">
            Berekende resultaten
          </h2>

          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">
            {Object.entries(result).map(([name, value]) => (
              <div
                key={name}
                className="bg-surface border border-context-border rounded-xl p-4"
              >
                <h3 className="text-sm text-muted-text">
                  {resultLabels[name] ?? name}
                </h3>

                <p className="text-3xl font-semibold mt-2">
                  {value.toLocaleString("nl-NL", {
                    maximumFractionDigits: 2,
                  })}
                </p>
              </div>
            ))}
          </div>
        </section>
      )}
    </div>
  );
}
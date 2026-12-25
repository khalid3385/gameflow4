import { useEffect, useMemo, useState } from 'react'

import './RestaurantProfielen.css'

import {
  doelstellingen,
  restaurantProfielen,
} from './ProfielGegevens'

import { berekenProfielWaarden } from './BerekenProfielwaarden'

import ProfielKeuzeknoppen from './ProfielKeuzeknoppen'
import DoelstellingenKeuze from './DoelstellingenKeuze'
import WaardenTabel from './WaardenTabel'

import {
  saveProfielWaarden,
  getSavedProfielWaarden,
  type SavedProfielWaarde,
} from '../../api/teams'

type RestaurantProfielenProps = {
  joinCode?: string
  profileNumber?: number
}

// Zet de opgeslagen waarden en doelstellingen in de juiste volgorde.
function verwerkProfielWaarden(resultaat: SavedProfielWaarde[]) {
  const waarden = doelstellingen.map((naam) => {
    const kpi = resultaat.find((item) => item.kpiNaam === naam)

    if (!kpi) {
      throw new Error('Onvolledige profielwaarden ontvangen.')
    }

    return kpi.beginwaarde
  })

  const gekozen = doelstellingen
    .map((naam, index) =>
      resultaat.some(
        (item) => item.kpiNaam === naam && item.isGekozen,
      )
        ? index
        : -1,
    )
    .filter((index) => index !== -1)

  if (gekozen.length !== 3) {
    throw new Error('Ongeldige opgeslagen doelstellingen.')
  }

  return { waarden, gekozen }
}

export default function RestaurantProfielen({
  joinCode,
  profileNumber,
}: RestaurantProfielenProps) {

  // Bewaar het geselecteerde restaurantprofiel.
  const [geselecteerdProfielId, setGeselecteerdProfielId] =
    useState<number>(profileNumber ?? 1)

  // Bewaar de gekozen doelstellingen.
  const [gekozenDoelstellingen, setGekozenDoelstellingen] =
    useState<number[]>([])

  // Bewaar de status van het ophalen en opslaan.
  const [loading, setLoading] = useState(Boolean(joinCode))
  const [loadError, setLoadError] = useState('')
  const [saving, setSaving] = useState(false)
  const [savedWaarden, setSavedWaarden] =
    useState<number[] | null>(null)
  const [saveError, setSaveError] = useState('')

  // Zoek het geselecteerde restaurantprofiel op.
  const geselecteerdProfiel = restaurantProfielen.find(
    (profiel) => profiel.id === geselecteerdProfielId,
  )

  // Haal eerder opgeslagen profielwaarden op.
  useEffect(() => {
    if (!joinCode) return

    const controller = new AbortController()

    async function loadData(code: string) {
      setLoading(true)
      setLoadError('')

      try {
        const resultaat = await getSavedProfielWaarden(
          code,
          controller.signal,
        )

        if (controller.signal.aborted) return

        // Als er nog niets is opgeslagen, mag het team kiezen.
        if (resultaat.length === 0) {
          setSavedWaarden(null)
          setGekozenDoelstellingen([])
          return
        }

        const { waarden, gekozen } =
          verwerkProfielWaarden(resultaat)

        setSavedWaarden(waarden)
        setGekozenDoelstellingen(gekozen)
      } catch (error) {
        if (!controller.signal.aborted) {
          setLoadError(
            error instanceof Error
              ? error.message
              : 'Ophalen mislukt.',
          )
        }
      } finally {
        if (!controller.signal.aborted) {
          setLoading(false)
        }
      }
    }

    void loadData(joinCode)

    return () => controller.abort()
  }, [joinCode])

  // Bereken de nieuwe waarden zodra de selectie verandert.
  const berekening = useMemo(() => {
    if (!geselecteerdProfiel) {
      return {
        waarden: [],
        foutmelding: 'Het restaurantprofiel kon niet worden gevonden.',
      }
    }

    return berekenProfielWaarden(
      geselecteerdProfiel.waarden,
      gekozenDoelstellingen,
    )
  }, [geselecteerdProfiel, gekozenDoelstellingen])

  // Sla de gekozen doelstellingen op via de backend.
  async function handleSave() {
    if (
      !joinCode ||
      loading ||
      loadError ||
      gekozenDoelstellingen.length !== 3 ||
      berekening.foutmelding ||
      saving ||
      savedWaarden !== null
    ) {
      return
    }

    setSaving(true)
    setSaveError('')

    try {
      const resultaat = await saveProfielWaarden(
        joinCode,
        gekozenDoelstellingen,
      )

      const { waarden, gekozen } =
        verwerkProfielWaarden(resultaat)

      setSavedWaarden(waarden)
      setGekozenDoelstellingen(gekozen)
    } catch (error) {
      setSaveError(
        error instanceof Error
          ? error.message
          : 'Opslaan mislukt.',
      )
    } finally {
      setSaving(false)
    }
  }

  // Verander het restaurantprofiel in de preview.
  function kiesProfiel(profielId: number) {
    setGeselecteerdProfielId(profielId)
    setGekozenDoelstellingen([])
  }

  // Selecteer of deselecteer een doelstelling.
  function wisselDoelstelling(index: number) {
    if (loading || saving || savedWaarden !== null) return

    setSaveError('')

    setGekozenDoelstellingen((huidigeKeuze) => {

      if (huidigeKeuze.includes(index)) {
        return huidigeKeuze.filter(
          (gekozenIndex) => gekozenIndex !== index,
        )
      }

      if (huidigeKeuze.length >= 3) {
        return huidigeKeuze
      }

      return [...huidigeKeuze, index]
    })
  }

  // Toon een laadmelding.
  if (loading) {
    return (
      <p className="p-6" role="status">
        Profielwaarden ophalen...
      </p>
    )
  }

  // Toon een foutmelding als het ophalen mislukt.
  if (loadError) {
    return (
      <p className="p-6 text-red-600" role="alert">
        {loadError}
      </p>
    )
  }

  // Controleer of het restaurantprofiel bestaat.
  if (!geselecteerdProfiel) {
    return (
      <section className="restaurant-profiles">
        <p className="calculation-error">
          Het restaurantprofiel kon niet worden gevonden.
        </p>
      </section>
    )
  }

  return (
    <section className="restaurant-profiles">

      <h2>Restaurantprofielen</h2>

      <p>
        {savedWaarden !== null
          ? 'De doelstellingen van jouw team zijn opgeslagen.'
          : joinCode
            ? 'Bekijk jouw restaurantprofiel en selecteer drie doelstellingen.'
            : 'Kies een restauranttype en selecteer drie doelstellingen.'}
      </p>

      {/* Profielkeuze is alleen beschikbaar in de preview. */}
      {!joinCode && (
        <ProfielKeuzeknoppen
          profielen={restaurantProfielen}
          geselecteerdProfielId={geselecteerdProfielId}
          bijProfielKeuze={kiesProfiel}
        />
      )}

      <hr />

      {/* Toon de beginwaarden van het restaurant. */}
      <div className="profile-details">

        <h2>{geselecteerdProfiel.naam}</h2>

        <h3>Beginwaarden</h3>

        <WaardenTabel
          doelstellingen={doelstellingen}
          beginWaarden={geselecteerdProfiel.waarden}
        />

      </div>

      <hr />

      {/* Blokkeer wijzigingen tijdens en na het opslaan. */}
      <fieldset
        disabled={saving || savedWaarden !== null}
        className="border-0 p-0 m-0 min-w-0"
      >
        <DoelstellingenKeuze
          doelstellingen={doelstellingen}
          beginWaarden={geselecteerdProfiel.waarden}
          gekozenDoelstellingen={gekozenDoelstellingen}
          bijDoelstellingKeuze={wisselDoelstelling}
        />
      </fieldset>

      {/* Toon de nieuwe of opgeslagen puntenverdeling. */}
      {gekozenDoelstellingen.length === 3 && (
        <div className="calculation-result">

          <hr />

          <h2>
            {savedWaarden !== null
              ? 'Opgeslagen puntenverdeling'
              : 'Nieuwe puntenverdeling'}
          </h2>

          {savedWaarden === null && berekening.foutmelding ? (
            <p className="calculation-error" role="alert">
              {berekening.foutmelding}
            </p>
          ) : (
            <>
              <p className="calculation-note">
                De gekozen doelstellingen krijgen elk 7 punten erbij.
                De overige doelstellingen leveren samen 21 punten in.
              </p>

              <WaardenTabel
                doelstellingen={doelstellingen}
                beginWaarden={geselecteerdProfiel.waarden}
                nieuweWaarden={savedWaarden ?? berekening.waarden}
              />

              {joinCode && (
                <div className="mt-4">

                  <button
                    type="button"
                    onClick={handleSave}
                    disabled={saving || savedWaarden !== null}
                    className="bg-primary text-primary-text px-5 py-2 rounded-lg disabled:opacity-50"
                  >
                    {saving
                      ? 'Opslaan...'
                      : savedWaarden !== null
                        ? 'Opgeslagen'
                        : 'Doelstellingen opslaan'}
                  </button>

                  {savedWaarden !== null && (
                    <p
                      role="status"
                      className="text-green-600 mt-2"
                    >
                      De profielwaarden zijn succesvol opgeslagen.
                    </p>
                  )}

                  {saveError && (
                    <p
                      role="alert"
                      className="text-red-600 mt-2"
                    >
                      {saveError}
                    </p>
                  )}

                </div>
              )}
            </>
          )}

        </div>
      )}

    </section>
  )
}
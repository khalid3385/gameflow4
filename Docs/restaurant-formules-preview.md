# GameFlow 4 | Overdracht tijdelijke formules en rondeproef

## Lokaal starten
Gebruik de werkmap gameflow4-formules op feature/restaurant-formules-preview met de bestaande C# preview en Vite-proxy. Plaats beide ronde-preview bestanden direct naast vite.config.ts. Geen wijziging aan main.tsx nodig voor deze extra pagina.

Start in twee PowerShell-terminals vanuit de hoofdmap. Gebruik in de eerste terminal de tijdelijke instelling alleen als DefaultConnection ontbreekt. Die instelling verwijst bewust naar een onbereikbare lokale SQL-server. Aanmelden en andere databasefuncties werken daarmee niet. Sluit deze terminal na de proef om de tijdelijke instellingen te verwijderen.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__DefaultConnection = "Server=127.0.0.1,1;Database=RestaurantSimPreview;Integrated Security=True;Connect Timeout=1;"
dotnet run --project RestaurantSim-backend/RestaurantSim.csproj --no-launch-profile --urls http://localhost:5176
```

```powershell
npm --prefix RestaurantSim-frontend run dev
```

Open op het Vite-adres /ronde-preview.html. De eerdere React-pagina staat op /preview/restaurant-formules. Gebruik op beide pagina’s uitsluitend testgegevens.

## Controle met tijdelijke formules
1. Verwerk ronde 1. Team A heeft 2 chefs, capaciteit 40, 40 klanten en €900 inkomsten. Team B heeft 3 chefs, capaciteit 60, 60 klanten en €1.350 inkomsten.
2. Geef A in ronde 2 vier chefs. Verwacht capaciteit 80, 70 klanten en €1.575 inkomsten. B blijft gelijk. Kies ronde 1 terug en controleer A opnieuw op €900.
3. Stop de backend en probeer een ronde te verwerken. Er mag geen nieuwe ronde bijkomen. Start de backend opnieuw en probeer opnieuw.
4. Na vier rondes stopt de proef. Nieuwe proef of vernieuwen wist de lokale historie. De instellingen blijven tussen rondes staan. Vorige uitkomsten beïnvloeden de volgende berekening nog niet.

## Waar vervangen of verwijderen
Zoek in VS Code met Ctrl+Shift+F naar TEMP-47 voor de nieuwe onderdelen. De volgende paden zijn relatief aan de projectmap.

| Bestand | Actie bij integratie |
| --- | --- |
| RestaurantSim-frontend/ronde-preview.js | TEMP-47-A bevat demo-ID, vier rondes, teamnamen, vijf invoervelden en vaste overige instellingen in settings(). Gebruik de echte ingediende instellingen uit de sessie op de server. |
| RestaurantSim-frontend/ronde-preview.js | TEMP-47-B doet twee losse previewaanvragen. Laat de host straks één geautoriseerde rondeactie uitvoeren. Laat de server teams, instellingen en het eventuele ronde-event ophalen. |
| RestaurantSim-frontend/ronde-preview.js | TEMP-47-C bewaart alleen in een Map. Sla per sessie, ronde en team de invoer en resultaten samen op. Verwerk de ronde één keer met een databasecontrole en transactie. Bij een fout blijft de ronde open. |
| RestaurantSim-frontend/ronde-preview.js | TEMP-47-D toont tien statistieken. Koppel de opgeslagen resultaten aan de bestaande dashboards zodra de groep de KPI-definities en eenheden bevestigt. |
| RestaurantSim-frontend/ronde-preview.html | Verwijder samen met ronde-preview.js zodra de echte schermen de proef vervangen. |
| RestaurantSim-backend/Services/RestaurantBerekeningService.cs | Behoud Bereken(Restaurant) als ingang zolang de definitieve invoer past. Vervang onderstaande methoden in overleg met George. |
| RestaurantSim.Tests/RestaurantBerekeningTests.cs | Pas de verwachte waarden aan bij definitieve spelregels. Behoud relevante grensgevallen. |
| RestaurantSim-backend/EndPoints/TempRestaurantPreviewEndpoints.cs | Verwijder de tijdelijke POST /api/preview/restaurant-formules en het previewrequest na integratie. |
| RestaurantSim-backend/Program.cs | Verwijder MapRestaurantPreviewEndpoints(). Verplaats AddScoped<RestaurantBerekeningService>() buiten de developmentcontrole als de echte rondeverwerking deze service gebruikt. |
| RestaurantSim-frontend/src/comps/pages/preview/RestaurantFormulesPreview.tsx | Verwijder het losse React-testformulier met initialValues, groups, resultLabels en handleBereken. |
| RestaurantSim-frontend/src/main.tsx | Verwijder de import en de ontwikkelroute preview/restaurant-formules. |
| RestaurantSim-frontend/vite.config.ts | Verwijder alleen de proxy voor /api/preview zodra beide previews weg zijn. |

## Tijdelijke berekeningen in RestaurantBerekeningService.cs
| Methode | Tijdelijke regel |
| --- | --- |
| BerekenChefTevredenheid | 50 + trainingsbudget / 100 |
| BerekenObersTevredenheid | 50 + personeelsvoorzieningen / 100 |
| BerekenSalesStaffTevredenheid | 50 + personeelzorg / 100 |
| BerekenKlantTevredenheid | Gemiddelde kwaliteit van chefs, ingrediënten en obers × 10 |
| BerekenHygiene | Apparatuurkwaliteit × 10 |
| BerekenCapaciteit | Kleinste van chefs × 20 en obers × 30, minimaal nul |
| BerekenAantalKlanten | 50 + advertenties / 10 + eventbudget / 20, begrensd door capaciteit en afgerond naar beneden |
| BerekenSalarisKosten | Chefs × 2000 + obers × 1500 + salessalaris |
| BerekenTotaleKosten | Salarissen, ingrediënten, advertenties, eventbudget en drie HR-budgetten |
| BerekenTotaleInkomsten | Klanten × prijs × (1 − korting / 100) |

Tevredenheid, hygiëne en korting zijn begrensd op 0–100. Sales.Events is een budget. Het hostevent van REQ-14, financiën, profielgewichten en officiële scores ontbreken in deze proef.

## Voor de gezamenlijke review
Stem issue #47 af met de groep. Controleer bij Jacob hoe de ingediende keuzes per team en ronde worden vastgelegd. Spreek met George de invoer en uitvoer af. Laat bij het afsluiten van een ronde de server de rechten, volledigheid, grenzen en sessiekoppeling controleren. StartRoundAsync verhoogt in de bekeken versie alleen de rondeteller. Test na integratie ook gelijktijdige aanvragen, herladen uit SQL Server en de juiste dashboardrechten. Deze proef alleen bewijst REQ-12, 13, 15, 16, 23, 24 en 26 nog niet volledig.



## Testresultaten – 28 december 2026

| Test | Resultaat |
| --- | --- |
| Backend compilatie | Geslaagd |
| Backend unit tests (50 tests, eerdere formulecommit) | Geslaagd |
| Frontend productiebuild | Geslaagd |
| Berekening voor twee teams | Geslaagd |
| Herberekening na gewijzigde instellingen | Geslaagd |
| Onafhankelijke resultaten per team | Geslaagd |
| Resultaten van eerdere rondes bekijken | Geslaagd |
| Vier rondes verwerken | Geslaagd |
| Vijfde ronde blokkeren in de preview | Geslaagd |

## Openstaande integratie

- George: definitieve formules implementeren.
- Jacob: opgeslagen restaurantinstellingen koppelen.
- Thijs: sessiebeheer koppelen aan de rondeverwerking.
- Gezamenlijk: resultaten per team en ronde opslaan
  en koppelen aan de bestaande dashboards.

De rondeproef is een lokale ontwikkelomgeving.
De volledige gameflow met echte sessies, autorisatie
en databaseopslag is nog niet end-to-end getest.

De foutafhandeling bij een onbereikbare backend
moet nog afzonderlijk worden getest.

De bestaande NU1902-waarschuwing in het backendproject
moet afzonderlijk worden opgepakt.
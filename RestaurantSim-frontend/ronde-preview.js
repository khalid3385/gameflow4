// TEMP-47: alleen voor de lokale Vite-ontwikkelserver.
if (!import.meta.env.DEV) throw new Error("Alleen beschikbaar tijdens ontwikkeling");
const get = selector => document.querySelector(selector);
const form = get("form");
const status = get("#status");
const historyPanel = get("#history");
const picker = get("select");

// TEMP-47-A: vervang door sessie, teams en ingediende instellingen uit de backend.
const sessionId = "demo";
const maxRounds = 4;
const teams = ["A", "B"];
const fields = [
  ["chefAantal","Aantal chefs",100], ["obersAantal","Aantal obers",100],
  ["gemiddeldePrijs","Gemiddelde prijs (€)",1000], ["kortingPercentage","Korting (%)",100],
  ["advertenties","Advertentiebudget (€)",100000]
];
function settings(team) {
  return {
    keuken:{chefAantal:team === "A" ? 2 : 3,chefKwaliteit:8,apparatuurKwaliteit:6,
      ingredientenKwaliteit:7,ingredientenHoeveelheid:500},
    vloer:{obersAantal:3,obersKwaliteit:9},
    sales:{advertenties:100,kortingPercentage:10,events:200,salesStaffSalaris:1000,gemiddeldePrijs:25},
    hr:{trainingsbudget:1000,personeelsvoorzieningen:500,personeelZorg:200}
  };
}
const labels = {
  capaciteit:"Capaciteit",aantalKlanten:"Aantal klanten",totaleInkomsten:"Inkomsten (€)",
  totaleKosten:"Kosten (€)",salarisKosten:"Salarissen (€)",chefTevredenheid:"Chefs (%)",
  obersTevredenheid:"Obers (%)",salesStaffTevredenheid:"Sales (%)",
  klantTevredenheid:"Klanten tevreden (%)",hygiene:"Hygiëne (%)"
};
for (const team of teams) {
  const box = document.createElement("fieldset");
  const values = settings(team);
  box.innerHTML = '<h2>Team '+team+'</h2>';
  for (const [key,label,max] of fields) {
    const initial = values.keuken[key] ?? values.vloer[key] ?? values.sales[key];
    box.innerHTML += '<label>'+label+'<input required type="number" min="0" max="'+max+
      '" step="'+(key.endsWith("Aantal") ? 1 : 0.01)+'" name="'+team+key+'" value="'+initial+'"></label>';
  }
  get("#teams").append(box);
}
function readTeam(team) {
  const input = settings(team);
  for (const [key] of fields) {
    const group = Object.values(input).find(part => Object.hasOwn(part,key));
    group[key] = form.elements.namedItem(team+key).valueAsNumber;
  }
  return {teamId:team,input};
}

// TEMP-47-B: echte previewservice. Vervang later door één serveractie per ronde.
async function calculate({teamId,input}) {
  const response = await fetch("/api/preview/restaurant-formules",{
    method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(input),
    signal:AbortSignal.timeout(15000)
  });
  if (!response.ok) throw new Error();
  const stats = await response.json();
  if (!Object.keys(labels).every(key => Number.isFinite(stats[key]))) throw new Error();
  return {teamId,input,stats};
}

// TEMP-47-C: alleen geheugen van deze pagina. Geen database of gedeelde vergrendeling.
const rounds = new Map();
let busy = false;
function update() {
  const finished = rounds.size >= maxRounds;
  get("#title").textContent = finished ? "Proef afgerond" : "Ronde "+(rounds.size+1)+" van "+maxRounds;
  form.querySelectorAll("fieldset,button[type=submit]").forEach(el => el.disabled = busy || finished);
  get("#reset").disabled = busy;
  historyPanel.hidden = !rounds.size;
}
// TEMP-47-D: lokale vergelijking. Later lezen de dashboards opgeslagen resultaten.
function showResults() {
  const round = rounds.get(Number(picker.value));
  if (!round) return;
  const body = get("tbody");
  body.replaceChildren();
  for (const [key,label] of Object.entries(labels)) {
    const row = body.insertRow();
    const heading = document.createElement("th");
    heading.scope = "row";
    heading.textContent = label;
    row.append(heading);
    for (const team of teams) {
      const result = round.results.find(item => item.teamId === team);
      row.insertCell().textContent = result.stats[key].toLocaleString("nl-NL",{maximumFractionDigits:2});
    }
  }
}
picker.onchange = showResults;
form.onsubmit = async event => {
  event.preventDefault();
  if (busy || rounds.size >= maxRounds || !form.reportValidity()) return;
  const number = rounds.size+1;
  const inputs = teams.map(readTeam);
  busy = true;
  update();
  status.textContent = "Beide teams berekenen…";
  try {
    const results = await Promise.all(inputs.map(calculate));
    rounds.set(number,{sessionId,number,results});
    picker.add(new Option("Ronde "+number,String(number)));
    picker.value = String(number);
    showResults();
    status.textContent = "Ronde "+number+" voor beide teams verwerkt.";
  } catch {
    status.textContent = "Ronde "+number+" niet toegevoegd. Controleer de backend en probeer opnieuw.";
  } finally {
    busy = false;
    update();
  }
};
get("#reset").onclick = () => {
  if (rounds.size && !confirm("Alle lokale rondes wissen?")) return;
  rounds.clear();
  picker.replaceChildren();
  form.reset();
  status.textContent = "";
  update();
};
update();
get("main").hidden = false;

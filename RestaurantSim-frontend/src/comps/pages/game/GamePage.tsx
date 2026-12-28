import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router";
import { Card2, CardBody } from "../../util/card/Card2";
import { CardHeader } from "../../util/card/CardHeader";
import Button from "../../util/Button";
import { lookupTeam, type TeamMember } from "../../../api/teams";
import { JOIN_CODE_KEY, readTabValue } from "../../util/tabStorage";
import { MAX_ROUNDS } from "./rounds";
import {
  doelstellingen,
  restaurantProfielen,
} from "../../../Components/RestaurantProfielen/ProfielGegevens";
import { berekenProfielWaarden } from "../../../Components/RestaurantProfielen/BerekenProfielwaarden";

type GameTeam = {
  id: number;
  name: string;
  profileNumber: number;
  joinCode: string;
  members: TeamMember[];
  gameStarted: boolean;
  currentRound: number;
};

type Step = "welcome" | "profile" | "goals" | "waiting";

const STEPS: { id: Step; label: string }[] = [
  { id: "welcome", label: "Welcome" },
  { id: "profile", label: "Your restaurant" },
  { id: "goals", label: "Goals" },
  { id: "waiting", label: "Round" },
];

const MAX_GOALS = 3;

function goalsKey(joinCode: string) {
  return `restauflow.chosenGoals.${joinCode}`;
}

function readChosenGoals(joinCode: string): number[] {
  try {
    const raw = sessionStorage.getItem(goalsKey(joinCode));
    const parsed: unknown = raw ? JSON.parse(raw) : [];
    return Array.isArray(parsed) ? parsed.filter((n) => typeof n === "number") : [];
  } catch {
    return [];
  }
}

export default function GamePage() {
  const [team, setTeam] = useState<GameTeam | null>(null);
  const [loading, setLoading] = useState(() => Boolean(readTabValue(JOIN_CODE_KEY)));
  const [error, setError] = useState("");
  const [step, setStep] = useState<Step>("welcome");
  const [chosen, setChosen] = useState<number[]>([]);
  const [confirmed, setConfirmed] = useState(false);

  useEffect(() => {
    const code = readTabValue(JOIN_CODE_KEY);
    if (!code) return;

    const controller = new AbortController();
    (async () => {
      try {
        const response = await lookupTeam(code, controller.signal);
        if (!response.ok) throw new Error("Could not load your team.");
        const joined: GameTeam = await response.json();
        if (controller.signal.aborted) return;

        setTeam(joined);
        const saved = readChosenGoals(joined.joinCode);
        setChosen(saved);
        if (saved.length === MAX_GOALS) {
          setConfirmed(true);
          setStep("waiting");
        }
      } catch {
        if (!controller.signal.aborted) {
          setError("Could not load your team. Go back and join again.");
        }
      } finally {
        if (!controller.signal.aborted) setLoading(false);
      }
    })();

    return () => controller.abort();
  }, []);

  // Check every 3 seconds whether the host has started a round.
  useEffect(() => {
    const joinCode = team?.joinCode;
    if (!joinCode) return;

    const interval = setInterval(async () => {
      try {
        const response = await lookupTeam(joinCode);
        if (!response.ok) return;

        const fresh: GameTeam = await response.json();
        setTeam((current) =>
          current && current.currentRound !== fresh.currentRound
            ? { ...current, currentRound: fresh.currentRound }
            : current,
        );
      } catch {
        // Ignore: the next check tries again.
      }
    }, 3000);

    return () => clearInterval(interval);
  }, [team?.joinCode]);

  const profile = restaurantProfielen.find(
    (p) => p.id === team?.profileNumber,
  );

  const result = useMemo(
    () =>
      profile
        ? berekenProfielWaarden(profile.waarden, chosen)
        : { waarden: [], foutmelding: null },
    [profile, chosen],
  );

  function toggleGoal(index: number) {
    setChosen((current) => {
      if (current.includes(index)) return current.filter((i) => i !== index);
      if (current.length >= MAX_GOALS) return current;
      return [...current, index];
    });
  }

  function confirmGoals() {
    if (!team || chosen.length !== MAX_GOALS || result.foutmelding) return;
    try {
      sessionStorage.setItem(goalsKey(team.joinCode), JSON.stringify(chosen));
    } catch {
      // Choice stays in memory when browser storage is unavailable.
    }
    setConfirmed(true);
    setStep("waiting");
  }

  if (loading) return <p className="m-10" role="status">Loading your game...</p>;

  if (!team || !profile) {
    return (
      <div className="flex flex-1 items-center justify-center">
        <Card2 className="w-110 border border-context-border bg-surface">
          <CardBody>
            <CardHeader
              title="No game found"
              description={error || "Join a team first to take part in a game."}
            />
            <Link to="/join" className="text-center underline">
              Go to Join
            </Link>
          </CardBody>
        </Card2>
      </div>
    );
  }

  const stepIndex = STEPS.findIndex((s) => s.id === step);

  if (team.currentRound > 0 && confirmed) {
    return (
      <div className="flex flex-1 flex-col gap-5 m-10 max-w-4xl mx-auto w-full">
        <Stepper currentIndex={STEPS.length - 1} />

        <Screen
          title={`Round ${team.currentRound} of ${MAX_ROUNDS}`}
          description={
            team.currentRound >= MAX_ROUNDS
              ? "This is the final round. Here is your restaurant as you play it."
              : "The host has started the round. Here is your restaurant as you play it."
          }
          action={null}
        >
          <div className="grid gap-3 sm:grid-cols-3">
            <Fact label="Round" value={String(team.currentRound)} />
            <Fact label="Restaurant" value={profile.naam} />
            <Fact
              label="Your goals"
              value={chosen.map((i) => doelstellingen[i]).join(", ")}
            />
          </div>
          <div className="flex flex-col gap-2">
            <h3 className="font-medium">Your values</h3>
            <ValuesTable begin={profile.waarden} next={result.waarden} />
          </div>
        </Screen>
      </div>
    );
  }

  return (
    <div className="flex flex-1 flex-col gap-5 m-10 max-w-4xl mx-auto w-full">
      <Stepper currentIndex={stepIndex} />

      {team.currentRound > 0 && !confirmed && (
        <p
          role="status"
          className="rounded-xl border border-primary bg-primary/10 p-3 text-sm"
        >
          Round {team.currentRound} of {MAX_ROUNDS} has started. Confirm your
          goals to take part.
        </p>
      )}

      {step === "welcome" && (
        <Screen
          title={`Welcome, ${team.name}!`}
          description="The host has started the simulation. Here is what you need to know before round 1."
          action={<Next onClick={() => setStep("profile")}>See your restaurant</Next>}
        >
          <div className="grid gap-3 sm:grid-cols-3">
            <Fact label="Your team" value={team.name} />
            <Fact label="Restaurant type" value={profile.naam} />
            <Fact label="Team members" value={String(team.members.length)} />
          </div>
          <ul className="list-disc pl-5 text-sm text-muted-text flex flex-col gap-1">
            <li>Every team runs a restaurant of a different type.</li>
            <li>You choose {MAX_GOALS} goals to focus on. They get extra weight.</li>
            <li>The better your decisions each round, the higher you climb on the leaderboard.</li>
          </ul>
        </Screen>
      )}

      {step === "profile" && (
        <Screen
          title={`You run a ${profile.naam} restaurant`}
          description="These are your starting values. Together they add up to 100 points."
          action={
            <>
              <Back onClick={() => setStep("welcome")} />
              <Next onClick={() => setStep("goals")}>
                {confirmed ? "Change your goals" : "Choose your goals"}
              </Next>
            </>
          }
        >
          <ValuesTable begin={profile.waarden} />
        </Screen>
      )}

      {step === "goals" && (
        <Screen
          title="Choose your goals"
          description={`Pick exactly ${MAX_GOALS}. Each chosen goal gains 7 points; the others give up points evenly.`}
          action={
            <>
              <Back onClick={() => setStep("profile")} />
              <Next
                onClick={confirmGoals}
                disabled={chosen.length !== MAX_GOALS || Boolean(result.foutmelding)}
              >
                Confirm goals
              </Next>
            </>
          }
        >
          <p className="text-sm font-medium">
            Selected: {chosen.length} / {MAX_GOALS}
          </p>
          <div className="grid gap-2 sm:grid-cols-2">
            {doelstellingen.map((name, index) => {
              const selected = chosen.includes(index);
              const locked = chosen.length === MAX_GOALS && !selected;
              return (
                <button
                  key={name}
                  type="button"
                  disabled={locked}
                  onClick={() => toggleGoal(index)}
                  aria-pressed={selected}
                  className={`flex items-center justify-between rounded-xl border p-3 text-left transition-all not-disabled:cursor-pointer disabled:opacity-40 ${
                    selected
                      ? "border-primary bg-primary/10"
                      : "border-context-border bg-white hover:bg-surface-hover"
                  }`}
                >
                  <span>{name}</span>
                  <span className="text-sm text-muted-text">
                    {profile.waarden[index]} pts
                  </span>
                </button>
              );
            })}
          </div>
          {result.foutmelding && (
            <p role="alert" className="text-sm text-red-600">
              {result.foutmelding}
            </p>
          )}
          {chosen.length === MAX_GOALS && !result.foutmelding && (
            <div className="flex flex-col gap-2">
              <h3 className="font-medium">Your new values</h3>
              <ValuesTable begin={profile.waarden} next={result.waarden} />
            </div>
          )}
        </Screen>
      )}

      {step === "waiting" && (
        <Screen
          title={`Round ${Math.min(team.currentRound + 1, MAX_ROUNDS)} of ${MAX_ROUNDS}`}
          description="Your goals are locked in. Wait for the host to open the next round."
          action={
            <Back onClick={() => setStep("goals")} label="Review your goals" />
          }
        >
          <div className="grid gap-3 sm:grid-cols-3">
            <Fact label="Restaurant" value={profile.naam} />
            <Fact
              label="Your goals"
              value={chosen.map((i) => doelstellingen[i]).join(", ")}
            />
            <Fact label="Leaderboard" value="Available after the first round" />
          </div>
          <div className="flex items-center gap-3 rounded-xl border border-context-border bg-white p-4">
            <span
              className="size-3 animate-pulse rounded-full bg-primary"
              aria-hidden
            />
            <span role="status">
              Waiting for round {Math.min(team.currentRound + 1, MAX_ROUNDS)} of{" "}
              {MAX_ROUNDS} to start...
            </span>
          </div>
        </Screen>
      )}
    </div>
  );
}

function Stepper({ currentIndex }: { currentIndex: number }) {
  return (
    <ol className="flex flex-wrap gap-2" aria-label="Progress">
      {STEPS.map((s, i) => (
        <li
          key={s.id}
          aria-current={i === currentIndex ? "step" : undefined}
          className={`rounded-full border px-3 py-1 text-sm ${
            i === currentIndex
              ? "border-primary bg-primary text-white"
              : i < currentIndex
                ? "border-context-border bg-surface-darker"
                : "border-context-border text-muted-text"
          }`}
        >
          {i + 1}. {s.label}
        </li>
      ))}
    </ol>
  );
}

function Screen({
  title,
  description,
  children,
  action,
}: {
  title: string;
  description: string;
  children: React.ReactNode;
  action: React.ReactNode;
}) {
  return (
    <Card2 className="border border-context-border bg-surface">
      <CardBody className="gap-5">
        <CardHeader title={title} description={description} size="lg" align="left" />
        {children}
        <div className="flex justify-end gap-2 pt-2">{action}</div>
      </CardBody>
    </Card2>
  );
}

function Fact({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-xl border border-context-border bg-white p-4">
      <p className="text-xs uppercase tracking-wide text-muted-text">{label}</p>
      <p className="mt-1 text-lg font-medium">{value}</p>
    </div>
  );
}

function ValuesTable({ begin, next }: { begin: number[]; next?: number[] }) {
  const total = (values: number[]) => values.reduce((sum, v) => sum + v, 0);

  return (
    <div className="overflow-x-auto rounded-xl border border-context-border bg-white">
      <table className="w-full text-sm">
        <thead className="bg-surface-darker text-left">
          <tr>
            <th className="p-2">Goal</th>
            <th className="p-2">Start</th>
            {next && <th className="p-2">New</th>}
            {next && <th className="p-2">Change</th>}
          </tr>
        </thead>
        <tbody>
          {doelstellingen.map((name, i) => {
            const diff = next ? next[i] - begin[i] : 0;
            return (
              <tr key={name} className="border-t border-context-border">
                <td className="p-2">{name}</td>
                <td className="p-2">{begin[i]}</td>
                {next && <td className="p-2">{next[i]}</td>}
                {next && (
                  <td
                    className={`p-2 ${
                      diff > 0 ? "text-green-700" : diff < 0 ? "text-red-600" : ""
                    }`}
                  >
                    {diff > 0 ? "+" : ""}
                    {diff}
                  </td>
                )}
              </tr>
            );
          })}
        </tbody>
        <tfoot>
          <tr className="border-t border-context-border font-medium">
            <td className="p-2">Total</td>
            <td className="p-2">{total(begin)}</td>
            {next && <td className="p-2">{total(next)}</td>}
            {next && <td className="p-2" />}
          </tr>
        </tfoot>
      </table>
    </div>
  );
}

function Next({
  children,
  onClick,
  disabled,
}: {
  children: React.ReactNode;
  onClick: () => void;
  disabled?: boolean;
}) {
  return (
    <Button
      onClick={onClick}
      disabled={disabled}
      className="bg-primary text-white hover:bg-primary-hover disabled:opacity-50"
    >
      {children}
    </Button>
  );
}

function Back({ onClick, label = "Back" }: { onClick: () => void; label?: string }) {
  return (
    <Button
      onClick={onClick}
      className="border border-context-border bg-white hover:bg-surface-hover"
    >
      {label}
    </Button>
  );
}

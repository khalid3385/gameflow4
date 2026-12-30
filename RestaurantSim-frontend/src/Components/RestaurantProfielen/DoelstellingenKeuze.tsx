
type DoelstellingenKeuzeProps = {
  doelstellingen: string[];
  beginWaarden: number[];
  gekozenDoelstellingen: number[];
  bijDoelstellingKeuze: (index: number) => void;
  uitgeschakeld?: boolean;
};

export default function DoelstellingenKeuze({
  doelstellingen,
  beginWaarden,
  gekozenDoelstellingen,
  bijDoelstellingKeuze,
  uitgeschakeld = false,
}: DoelstellingenKeuzeProps) {
  return (
    <div className="goal-selection">
      <h2>Kies je doelstellingen</h2>

      <p>
        Selecteer precies 3 doelstellingen.
        Elke gekozen doelstelling krijgt 7 punten erbij.
      </p>

      <p className="selected-count">
        Geselecteerd: {gekozenDoelstellingen.length} / 3
      </p>

      <div className="goal-list">
        {doelstellingen.map((doelstelling, index) => {
          const isGeselecteerd =
            gekozenDoelstellingen.includes(index);

          const isUitgeschakeld =
            uitgeschakeld ||
            (gekozenDoelstellingen.length === 3 &&
              !isGeselecteerd);

          return (
            <label className="goal-option" key={doelstelling}>
              <input
                type="checkbox"
                checked={isGeselecteerd}
                disabled={isUitgeschakeld}
                onChange={() => bijDoelstellingKeuze(index)}
              />

              <span>{doelstelling}</span>

              <span className="goal-start-value">
                {beginWaarden[index]} punten
              </span>
            </label>
          );
        })}
      </div>
    </div>
  );
}

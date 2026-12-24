
type WaardenTabelProps = {
  doelstellingen: string[];
  beginWaarden: number[];
  nieuweWaarden?: number[];
  gekozenDoelstellingen?: number[];
};

export default function WaardenTabel({
  doelstellingen,
  beginWaarden,
  nieuweWaarden,
  gekozenDoelstellingen = [],
}: WaardenTabelProps) {
  const beginTotaal = beginWaarden.reduce(
    (totaal, waarde) => totaal + waarde,
    0,
  );

  const nieuwTotaal = nieuweWaarden
    ? nieuweWaarden.reduce(
        (totaal, waarde) => totaal + waarde,
        0,
      )
    : null;

  const toontNieuweWaarden = nieuweWaarden !== undefined;

  return (
    <div className="table-container">
      <table>
        <thead>
          <tr>
            <th>Doelstelling</th>
            <th>Startgewicht</th>

            {toontNieuweWaarden && (
              <>
                <th>Nieuw gewicht</th>
                <th>Verschil</th>
                <th>Gekozen</th>
              </>
            )}
          </tr>
        </thead>

        <tbody>
          {doelstellingen.map((doelstelling, index) => {
            const verschil = toontNieuweWaarden
              ? nieuweWaarden[index] - beginWaarden[index]
              : 0;

            const gekozen =
              gekozenDoelstellingen.includes(index);

            return (
              <tr key={doelstelling}>
                <td>{doelstelling}</td>
                <td>{beginWaarden[index]}</td>

                {toontNieuweWaarden && (
                  <>
                    <td>{nieuweWaarden[index]}</td>

                    <td
                      className={
                        verschil > 0
                          ? "positive-change"
                          : verschil < 0
                            ? "negative-change"
                            : ""
                      }
                    >
                      {verschil > 0 ? "+" : ""}
                      {verschil}
                    </td>

                    <td>{gekozen ? "Ja" : "Nee"}</td>
                  </>
                )}
              </tr>
            );
          })}
        </tbody>
      </table>

      <p className="profile-total">
        Totaal startgewicht: {beginTotaal} / 100
      </p>

      {toontNieuweWaarden && (
        <p className="new-total">
          Totaal nieuw gewicht: {nieuwTotaal} / 100
        </p>
      )}
    </div>
  );
}

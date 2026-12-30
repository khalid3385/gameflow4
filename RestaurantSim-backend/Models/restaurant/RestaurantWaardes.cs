namespace RestaurantSim.Models.restaurant;

public class KeukenInstellingen // Headchef
{
    public int ChefAantal { get; set; }                     // int
    public int ChefKwaliteit { get; set; }                  // 1–5 of 1–10
    public int ApparatuurKwaliteit { get; set; }            // 1–5 of 1–10
    public int IngredientenKwaliteit { get; set; }          // 1–5 of 1–10
    public decimal IngredientenHoeveelheid { get; set; }    // budget (int/decimal)
}

public class VloerInstellingen // Floormanager
{
    public int Decoratie { get; set; }                      // int of 1–10
    public int ObersAantal { get; set; }                    // int
    public int ObersKwaliteit { get; set; }                 // 1–5 of 1–10
}

public class SalesInstellingen // Sales
{
    public decimal Advertenties { get; set; }               // budget (int/decimal)
    public float KortingPercentage { get; set; }            // % (bijv. 0.0 tot 100.0)
    public decimal Events { get; set; }                     // budget (int/decimal)
    public decimal SalesStaffSalaris { get; set; }          // salaris (int/decimal)
    public decimal GemiddeldePrijs { get; set; }            // int/decimal
}

public class HrInstellingen // HR
{
    public decimal Trainingsbudget { get; set; }            // int/decimal
    public decimal Personeelsvoorzieningen { get; set; }    // int/decimal
    public decimal PersoneelZorg { get; set; }              // int/decimal
}

public class FinancienInstellingen // Financiën
{
    public decimal LeningAanvragen { get; set; }            // of huidige schuld
    public decimal Aflossen { get; set; }
    public decimal Investeren { get; set; }
}
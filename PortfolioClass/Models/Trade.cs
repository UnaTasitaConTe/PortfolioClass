namespace PortfolioClass.Models
{
    public sealed class Trade
    {
        public string Ticker { get; init; } = default!;
        public string Action { get; init; } = default!; // "BUY" o "SELL"
        public decimal Shares { get; init; }            // cantidad (puede ser fraccional)
        public decimal Cash { get; init; }              // flujo de caja firmado: BUY(+) requiere efectivo, SELL(-) libera efectivo
        public override string ToString() =>
            $"{Ticker}: {Action} {Shares} shares (Cash: {Cash:C2})";
    }
}

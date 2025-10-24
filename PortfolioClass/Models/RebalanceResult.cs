namespace PortfolioClass.Models
{
    public sealed class RebalanceResult
    {
        public IReadOnlyList<Trade> Trades { get; init; } = [];
        public decimal TotalValue { get; init; }
        public Dictionary<string, decimal> CurrentValues { get; init; } = [];
        public Dictionary<string, decimal> TargetDollarByTicker { get; init; } = [];
    }
}

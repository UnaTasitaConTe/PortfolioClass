namespace PortfolioClass.Models
{
    /// <summary>
    /// Portafolio con:
    ///  - Positions: posiciones actuales en acciones (ticker -> shares).
    ///  - TargetAllocations: pesos objetivo (ticker -> weight). Se normalizan a suma 1.0.
    ///  - Universe: catálogo opcional de acciones para validación/precio.
    ///
    /// Lógica de rebalanceo (value-based):
    ///  1) Calcula el valor de mercado actual por ticker y total.
    ///  2) Calcula el objetivo en dólares por ticker (weight * total).
    ///  3) Diferencia (target - current) → dólares a comprar/vender.
    ///  4) Convierte dólares a acciones usando el precio de cada ticker.
    ///  5) Aplica lotes mínimos y redondeo opcional; filtra por tolerancia de efectivo.
    /// </summary>
    public sealed class Portfolio
    {
        public Dictionary<string, decimal> Positions { get; }
        public Dictionary<string, decimal> TargetAllocations { get; }
        public Dictionary<string, Stock> Universe { get; }

        public Portfolio(
            IDictionary<string, decimal> positions,
            IDictionary<string, decimal> targetAllocations,
            IDictionary<string, Stock>? universe = null)
        {
            Positions = positions?.ToDictionary(
                kv => kv.Key.Trim().ToUpperInvariant(),
                kv => kv.Value) ?? throw new ArgumentNullException(nameof(positions));

            TargetAllocations = targetAllocations?.ToDictionary(
                kv => kv.Key.Trim().ToUpperInvariant(),
                kv => kv.Value) ?? throw new ArgumentNullException(nameof(targetAllocations));

            Universe = (universe ?? new Dictionary<string, Stock>())
                .ToDictionary(kv => kv.Key.Trim().ToUpperInvariant(), kv => kv.Value);

            if (Positions.Keys.Count == 0 && TargetAllocations.Keys.Count == 0)
                throw new ArgumentException("Se requiere al menos un ticker en posiciones o en asignaciones objetivo.");
        }

        /// <summary>
        /// Normaliza pesos para que sumen exactamente 1.0.
        /// Soporta porcentajes tipo {AAPL: 60, META: 40}.
        /// </summary>
        private static Dictionary<string, decimal> NormalizeWeights(Dictionary<string, decimal> weights)
        {
            var sum = weights.Values.Sum();
            if (sum <= 0)
                throw new InvalidOperationException("Los pesos objetivo deben sumar un valor positivo.");

            return weights.ToDictionary(kv => kv.Key, kv => kv.Value / sum);
        }

        /// <summary>
        /// Calcula los trades necesarios para alcanzar la distribución objetivo.
        /// </summary>
        /// <param name="lastPrices">Precios más recientes por ticker (debe cubrir posiciones y objetivos).</param>
        /// <param name="minLotSize">Tamaño mínimo de lote (p.ej., 1 para acciones enteras, 0 para fraccional).</param>
        /// <param name="shareRounding">
        /// Decimales para redondear las acciones luego de aplicar lotes (p.ej., 3 => 0.001).
        /// Null = no redondear.
        /// </param>
        /// <param name="toleranceCash">Umbral en dólares para ignorar diferencias pequeñas.</param>
        public RebalanceResult Rebalance(
            IDictionary<string, decimal> lastPrices,
            decimal minLotSize = 0m,
            int? shareRounding = null,
            decimal toleranceCash = 0m)
        {
            if (lastPrices is null) throw new ArgumentNullException(nameof(lastPrices));

            var targets = NormalizeWeights(TargetAllocations);

            // Unión de tickers (tenidos o en objetivo)
            var tickers = new HashSet<string>(Positions.Keys);
            foreach (var t in targets.Keys) tickers.Add(t);

            // Validar precios
            var missing = tickers.Where(t => !lastPrices.ContainsKey(t)).ToList();
            if (missing.Count > 0)
                throw new KeyNotFoundException($"Faltan precios para: {string.Join(", ", missing)}");

            // Valores actuales
            var currentValues = new Dictionary<string, decimal>();
            decimal totalValue = 0m;

            foreach (var t in tickers.OrderBy(t => t))
            {
                var shares = Positions.TryGetValue(t, out var qty) ? qty : 0m;
                var inputPrice = lastPrices[t];

                // Si existe en el universo, “valida” via Stock.CurrentPrice(...)
                if (Universe.TryGetValue(t, out var stock))
                    inputPrice = stock.CurrentPrice(inputPrice);
                else
                {
                    // Aun sin universe, validamos positividad
                    if (inputPrice <= 0)
                        throw new ArgumentOutOfRangeException(nameof(lastPrices), $"Precio inválido para {t}: {inputPrice}");
                }

                var value = shares * inputPrice;
                currentValues[t] = value;
                totalValue += value;
            }

            if (totalValue <= 0)
                throw new InvalidOperationException("El valor total del portafolio es <= 0; no es posible re-balancear.");

            // Objetivo en dólares
            var targetDollar = tickers.ToDictionary(t => t, t => targets.GetValueOrDefault(t, 0m) * totalValue);

            // Diferencias en dólares (target - current)
            var dollarDiffs = tickers.ToDictionary(t => t, t => targetDollar[t] - currentValues.GetValueOrDefault(t, 0m));

            // Convertir a trades
            var trades = new List<Trade>();
            foreach (var t in tickers.OrderBy(t => t))
            {
                var price = lastPrices[t];
                var d = dollarDiffs[t];

                // Filtrar por tolerancia en efectivo
                if (Math.Abs(d) <= toleranceCash)
                    continue;

                // Cantidad de acciones cruda
                var rawShares = price == 0 ? 0 : d / price;

                // Ajuste por lote mínimo
                decimal snapped = rawShares;
                if (minLotSize > 0)
                {
                    // redondeo al múltiplo más cercano de minLotSize
                    snapped = Math.Round(rawShares / minLotSize, MidpointRounding.AwayFromZero) * minLotSize;
                }

                // Redondeo adicional (opcional)
                if (shareRounding.HasValue)
                    snapped = Math.Round(snapped, shareRounding.Value, MidpointRounding.AwayFromZero);

                if (snapped == 0m)
                    continue;

                var action = snapped > 0 ? "BUY" : "SELL";
                var cash = snapped * price; // firmado

                trades.Add(new Trade
                {
                    Ticker = t,
                    Action = action,
                    Shares = snapped,
                    Cash = cash
                });
            }

            return new RebalanceResult
            {
                Trades = trades,
                TotalValue = totalValue,
                CurrentValues = currentValues,
                TargetDollarByTicker = targetDollar
            };
        }
    }
}

namespace PortfolioClass.Models
{
    public sealed class Stock
    {
        public required string Ticker { get; init; }

        /// <summary>
        /// Retorna el último precio disponible que recibe como entrada.
        /// Se valida que sea positivo (en escenarios reales podrías agregar moneda, timestamp, etc.)
        /// </summary>
        /// 
        // <param name="latestPrice">El último precio disponible.</param>
        /// <returns>El último precio si es válido; de lo contrario, lanza una excepción.</returns>
        /// 
        public decimal CurrentPrice(decimal lastAvailablePrice)
        {
            if (lastAvailablePrice <= 0)
                throw new ArgumentOutOfRangeException(nameof(lastAvailablePrice), $"Precio inválido para {Ticker}: {lastAvailablePrice}");
            return lastAvailablePrice;
        }
    }
}

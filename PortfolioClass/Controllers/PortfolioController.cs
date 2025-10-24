using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PortfolioClass.Models;

namespace PortfolioClass.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PortfolioController : ControllerBase
    {
        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            return Ok(new { status = "Portfolio API is running." });
        }

        [HttpGet("portfolio/test")]
        public IActionResult Index()
        {
            var universe = new Dictionary<string, Stock>
            {
                ["META"] = new Stock { Ticker = "META" },
                ["AAPL"] = new Stock { Ticker = "AAPL" }
            };

            // Posiciones actuales: 5 META, 10 AAPL
            var positions = new Dictionary<string, decimal>
            {
                ["META"] = 5m,
                ["AAPL"] = 10m
            };

            // Asignación objetivo: 40% META, 60% AAPL
            var targets = new Dictionary<string, decimal>
            {
                ["META"] = 0.40m,
                ["AAPL"] = 0.60m
            };

            // Últimos precios
            var lastPrices = new Dictionary<string, decimal>
            {
                ["META"] = 400m,
                ["AAPL"] = 200m
            };

            var portfolio = new Portfolio(positions, targets, universe);


            var result = portfolio.Rebalance(
                  lastPrices: lastPrices,
                  minLotSize: 1m,
                  shareRounding: null,
                  toleranceCash: 5m
             );

            return Ok(result);
        }

    }
}

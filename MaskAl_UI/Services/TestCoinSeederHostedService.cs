using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Interfaces;

namespace MaskAl_UI.Services;

/// <summary>
/// Periyodik olarak BTC/USDT fiyat ve 24s hacmini çekip TestCoinService'i günceller;
/// TESTUSDT hareketi BTC grafiğine ve hacmine göre simüle edilir.
/// </summary>
public class TestCoinSeederHostedService : BackgroundService
{
    private readonly IBinanceRestClient _binance;
    private readonly TestCoinService _testCoin;
    private readonly ILogger<TestCoinSeederHostedService> _logger;
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    public TestCoinSeederHostedService(
        IBinanceRestClient binance,
        TestCoinService testCoin,
        ILogger<TestCoinSeederHostedService> logger)
    {
        _binance = binance;
        _testCoin = testCoin;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken).ConfigureAwait(false);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var ticker = await _binance.Get24hTickerAsync("BTCUSDT").ConfigureAwait(false);
                if (ticker != null && ticker.LastPrice > 0)
                {
                    _testCoin.UpdateFromBtc(ticker.LastPrice, ticker.Volume);
                    _logger.LogDebug("TestCoin seeder: BTC {BtcPrice} Vol24h {Vol}", ticker.LastPrice, ticker.Volume);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "TestCoin seeder: BTC ticker alınamadı.");
            }

            await Task.Delay(Interval, stoppingToken).ConfigureAwait(false);
        }
    }
}

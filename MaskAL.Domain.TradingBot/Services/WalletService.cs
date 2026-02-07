using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// Sanal cüzdan yönetimi - In-memory (production'da DB olacak)
/// </summary>
public class WalletService
{
    private readonly ILogger<WalletService> _logger;
    private static readonly ConcurrentDictionary<string, VirtualWallet> _wallets = new();

    public WalletService(ILogger<WalletService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Yeni cüzdan oluştur
    /// </summary>
    public VirtualWallet CreateWallet(string userId, decimal initialBalance = 10000m)
    {
        var wallet = new VirtualWallet
        {
            UserId = userId,
            InitialBalance = initialBalance,
            CurrentBalance = initialBalance,
            LockedBalance = 0,
            TotalValue = initialBalance,
            PeakTotalValue = initialBalance,
            TotalPnL = 0,
            TotalPnLPercent = 0
        };

        _wallets[userId] = wallet;
        _logger.LogInformation("Wallet created for {UserId}: ${Balance}", userId, initialBalance);
        
        return wallet;
    }

    /// <summary>
    /// Cüzdan bilgilerini al
    /// </summary>
    public VirtualWallet? GetWallet(string userId)
    {
        _wallets.TryGetValue(userId, out var wallet);
        return wallet;
    }

    /// <summary>
    /// Bakiye kontrolü
    /// </summary>
    public bool HasSufficientBalance(string userId, decimal amount)
    {
        var wallet = GetWallet(userId);
        return wallet != null && wallet.CurrentBalance >= amount;
    }

    /// <summary>
    /// Bakiye güncelle
    /// </summary>
    public void UpdateBalance(string userId, decimal amount)
    {
        var wallet = GetWallet(userId);
        if (wallet == null) return;

        wallet.CurrentBalance += amount;
        wallet.UpdatedAt = DateTime.UtcNow;
        
        _logger.LogInformation("Balance updated for {UserId}: {Amount:+0.00;-0.00}", userId, amount);
    }

    /// <summary>
    /// Fon kilitle (limit order için)
    /// </summary>
    public bool LockFunds(string userId, decimal amount)
    {
        var wallet = GetWallet(userId);
        if (wallet == null || wallet.CurrentBalance < amount)
            return false;

        wallet.CurrentBalance -= amount;
        wallet.LockedBalance += amount;
        wallet.UpdatedAt = DateTime.UtcNow;
        
        _logger.LogInformation("Locked ${Amount} for {UserId}", amount, userId);
        return true;
    }

    /// <summary>
    /// Fon kilidi aç (order cancel)
    /// </summary>
    public void UnlockFunds(string userId, decimal amount)
    {
        var wallet = GetWallet(userId);
        if (wallet == null) return;

        wallet.LockedBalance -= amount;
        wallet.CurrentBalance += amount;
        wallet.UpdatedAt = DateTime.UtcNow;
        
        _logger.LogInformation("Unlocked ${Amount} for {UserId}", amount, userId);
    }

    /// <summary>
    /// Toplam değeri güncelle (bakiye + pozisyon değeri)
    /// </summary>
    public void UpdateTotalValue(string userId, decimal positionValue)
    {
        var wallet = GetWallet(userId);
        if (wallet == null) return;

        wallet.TotalValue = wallet.CurrentBalance + wallet.LockedBalance + positionValue;
        if (wallet.TotalValue > wallet.PeakTotalValue)
            wallet.PeakTotalValue = wallet.TotalValue;
        if (wallet.PeakTotalValue <= 0 && wallet.InitialBalance > 0)
            wallet.PeakTotalValue = Math.Max(wallet.PeakTotalValue, wallet.InitialBalance);
        wallet.TotalPnL = wallet.TotalValue - wallet.InitialBalance;
        wallet.TotalPnLPercent = wallet.InitialBalance > 0 
            ? (wallet.TotalPnL / wallet.InitialBalance) * 100 
            : 0;
        wallet.UpdatedAt = DateTime.UtcNow;
    }
}

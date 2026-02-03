namespace MaskAL.Domain.Trading.Domain.OrderManagement.Entities;

/// <summary>
/// Emir durumu - yaşam döngüsü.
/// </summary>
public enum OrderStatus
{
    /// <summary>Oluşturuldu, henüz gönderilmedi</summary>
    Created = 0,

    /// <summary>Borsaya gönderildi, onay bekleniyor</summary>
    Pending = 1,

    /// <summary>Borsa tarafından kabul edildi, açık emir</summary>
    Open = 2,

    /// <summary>Kısmen doldu</summary>
    PartiallyFilled = 3,

    /// <summary>Tamamen doldu</summary>
    Filled = 4,

    /// <summary>Kullanıcı tarafından iptal edildi</summary>
    Cancelled = 5,

    /// <summary>Borsa tarafından reddedildi</summary>
    Rejected = 6,

    /// <summary>Süresi doldu (GTC olmayan emirler)</summary>
    Expired = 7
}

/// <summary>
/// Emir tipi.
/// </summary>
public enum OrderType
{
    /// <summary>Piyasa emri - anlık fiyattan</summary>
    Market = 0,

    /// <summary>Limit emir - belirli fiyattan</summary>
    Limit = 1,

    /// <summary>Stop-Loss - zarar kes</summary>
    StopLoss = 2,

    /// <summary>Stop-Limit - belirli fiyata ulaşınca limit emir</summary>
    StopLimit = 3,

    /// <summary>Take-Profit - kar al</summary>
    TakeProfit = 4,

    /// <summary>Trailing Stop - takipli stop</summary>
    TrailingStop = 5,

    /// <summary>OCO - One Cancels Other</summary>
    OCO = 6
}

/// <summary>
/// Emir yönü.
/// </summary>
public enum OrderSide
{
    Buy = 0,
    Sell = 1
}

/// <summary>
/// Emir geçerlilik süresi.
/// </summary>
public enum TimeInForce
{
    /// <summary>Good Till Cancelled - iptal edilene kadar</summary>
    GTC = 0,

    /// <summary>Immediate or Cancel - anında veya iptal</summary>
    IOC = 1,

    /// <summary>Fill or Kill - tamamen doldur veya iptal</summary>
    FOK = 2,

    /// <summary>Day - gün sonunda iptal</summary>
    Day = 3
}

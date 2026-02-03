namespace MaskAL.IdentityAuthority.Authorization.RBAC;

/// <summary>
/// Sistemdeki sabit roller.
/// </summary>
public static class AppRoles
{
    // Sistemin Tanrısı (Her şeyi görür)
    public const string SuperAdmin = "SuperAdmin";

    // Operasyonel Yönetici (Kullanıcı banlar, log bakar)
    public const string SystemOperator = "Operator";

    // Finansal Denetçi (Sadece okuma yetkisi vardır, silemez)
    public const string Auditor = "Auditor";

    // Standart Kullanıcı (Al-Sat yapar)
    public const string Trader = "Trader";

    // VIP Kullanıcı (Komisyon indirimi ve yüksek limitler)
    public const string VipTrader = "VipTrader";

    // KYC'si onaylanmamış kısıtlı kullanıcı
    public const string UnverifiedUser = "Unverified";
}
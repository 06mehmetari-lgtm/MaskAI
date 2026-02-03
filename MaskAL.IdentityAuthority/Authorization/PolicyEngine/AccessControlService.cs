using MaskAL.IdentityAuthority.Authorization.ABAC;
using MaskAL.IdentityAuthority.Authorization.RBAC;

namespace MaskAL.IdentityAuthority.Authorization.PolicyEngine;

public class AccessControlService
{
    /// <summary>
    /// Bir işlemin yapılıp yapılamayacağına karar verir.
    /// Hibrit yaklaşım: Önce Role bak (RBAC), sonra Şartlara bak (ABAC).
    /// </summary>
    public bool EvaluateAccess(AuthorizationContext context)
    {
        // 1. ADIM: Süper Admin her şeyi yapar (Bypass)
        if (context.Roles.Contains(AppRoles.SuperAdmin))
        {
            return true;
        }

        // 2. ADIM: Yasaklı ülkelerden erişim engeli (Coğrafi Kısıtlama)
        var bannedCountries = new[] { "KP", "IR" }; // Kuzey Kore, İran
        if (bannedCountries.Contains(context.CountryCode))
        {
            return false;
        }

        // 3. ADIM: Risk Skoru Kontrolü (Dinamik Güvenlik)
        // Eğer kullanıcı çok riskliyse, para çekmesine izin verme.
        if (context.RiskScore > 80 && context.Action == "Withdraw")
        {
            return false; // Çok riskli, reddet.
        }

        // 4. ADIM: KYC Kontrolü
        // Onaysız kullanıcı sadece "Profil" görebilir, işlem yapamaz.
        if (!context.IsKycVerified)
        {
            if (context.Resource == "Trade" || context.Resource == "Wallet")
            {
                return false;
            }
        }

        // 5. ADIM: VIP Limit Kontrolü
        // Normal kullanıcı 10.000 üstü işlem yapamaz, VIP yapabilir.
        if (context.TransactionAmount > 10000 && !context.Roles.Contains(AppRoles.VipTrader))
        {
            return false;
        }

        // Varsayılan olarak izin ver (Eğer yukarıdaki engellere takılmadıysa)
        return true;
    }
}
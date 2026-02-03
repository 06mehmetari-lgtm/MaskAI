using MaskAL.IdentityAuthority.Models;
using Microsoft.AspNetCore.Identity;

namespace MaskAL.IdentityAuthority.Authentication.SSO;

/// <summary>
/// Dış kimlik sağlayıcıları (External IdP) ile entegrasyon servisi.
/// </summary>
public class FederatedLoginService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public FederatedLoginService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    /// <summary>
    /// Google/Apple'dan gelen kullanıcıyı işler.
    /// Kullanıcı yoksa otomatik oluşturur (Auto-Provisioning).
    /// </summary>
    public async Task<ApplicationUser> ProcessExternalLoginAsync(string provider, string providerUserId, string email, string fullName)
    {
        // 1. Bu dış kullanıcı daha önce kayıt olmuş mu?
        var user = await _userManager.FindByLoginAsync(provider, providerUserId);

        if (user != null)
        {
            return user; // Zaten kayıtlı, giriş yap.
        }

        // 2. Email ile kayıtlı mı? (Hesap birleştirme)
        user = await _userManager.FindByEmailAsync(email);

        if (user == null)
        {
            // 3. Hiç yoksa yeni kullanıcı oluştur.
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                IsKycVerified = false, // Dışardan gelse bile KYC yapmalı
                EmailConfirmed = true // Google'dan geldiyse maili doğrudur
            };

            await _userManager.CreateAsync(user);
        }

        // 4. Dış sağlayıcıyı kullanıcıya bağla
        await _userManager.AddLoginAsync(user, new UserLoginInfo(provider, providerUserId, provider.ToUpper()));

        return user;
    }
}
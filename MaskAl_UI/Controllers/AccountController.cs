using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace MaskAl_UI.Controllers;

public class AccountController : Controller
{
    // Simple mock login since MaskAL.IdentityAuthority is separate service
    // In real scenario, this would redirect to Identity Server
    
    [HttpGet]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public IActionResult Login(string returnUrl = "/Home/Index")
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public async Task<IActionResult> Login(string username, string password, string returnUrl = "/Home/Index")
    {
        Console.WriteLine($"[LOGIN] Attempt - User: {username}, ReturnUrl: {returnUrl}");
        
        if (username == "admin" && password == "12345")
        {
            Console.WriteLine("[LOGIN] Credentials valid, creating claims...");
            
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, "Administrator")
            };

            var claimsIdentity = new ClaimsIdentity(claims, "Cookies");
            var authProperties = new AuthenticationProperties 
            { 
                IsPersistent = false, // Session cookie - 10 dakika timeout
                ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(10)
            };

            await HttpContext.SignInAsync("Cookies", 
                new ClaimsPrincipal(claimsIdentity), authProperties);
            
            Console.WriteLine($"[LOGIN] SignIn complete, redirecting to: {returnUrl}");
            return LocalRedirect(returnUrl);
        }

        Console.WriteLine("[LOGIN] Invalid credentials");
        ViewBag.Error = "Geçersiz kullanıcı adı veya şifre";
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("Cookies");
        return RedirectToAction("Login", "Account");
    }
}

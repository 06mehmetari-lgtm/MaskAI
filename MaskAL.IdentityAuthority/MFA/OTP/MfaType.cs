namespace MaskAL.IdentityAuthority.MFA.OTP;

public enum MfaType
{
    /// <summary>
    /// SMS ile gelen 6 haneli kod (Güvenliği düşüktür, SIM Swapping riski var).
    /// </summary>
    Sms = 1,

    /// <summary>
    /// E-posta ile gelen kod.
    /// </summary>
    Email = 2,

    /// <summary>
    /// Google Authenticator / Microsoft Authenticator (TOTP). En önerilen yöntem.
    /// </summary>
    AuthenticatorApp = 3,

    /// <summary>
    /// Parmak izi veya FaceID (FIDO2/WebAuthn).
    /// </summary>
    Biometric = 4,

    /// <summary>
    /// Donanım anahtarı (YubiKey).
    /// </summary>
    HardwareKey = 5
}
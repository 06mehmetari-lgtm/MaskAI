using System.Text.RegularExpressions;

namespace MaskAL.DataPlatform.DataEncryption.Tokenization;

/// <summary>
/// Kişisel Verileri (PII) maskeleyen yardımcı sınıf.
/// KVKK ve GDPR uyumluluğu için kritik.
/// </summary>
public static class PiiMasker
{
    // Email Maskeleme: a***@example.com
    public static string MaskEmail(string email)
    {
        if (string.IsNullOrEmpty(email)) return email;
        var parts = email.Split('@');
        if (parts.Length != 2) return email;

        var name = parts[0];
        if (name.Length > 2)
            name = name.Substring(0, 2) + "***";

        return $"{name}@{parts[1]}";
    }

    // TC/ID Maskeleme: 12*******89
    public static string MaskIdentityNumber(string idNumber)
    {
        if (string.IsNullOrEmpty(idNumber) || idNumber.Length < 4) return "****";
        return idNumber.Substring(0, 2) + new string('*', idNumber.Length - 4) + idNumber.Substring(idNumber.Length - 2);
    }

    // Kredi Kartı Maskeleme (PCI-DSS): **** **** **** 1234
    public static string MaskCreditCard(string pan)
    {
        if (string.IsNullOrEmpty(pan) || pan.Length < 4) return "****";
        return "**** **** **** " + pan.Substring(pan.Length - 4);
    }
}
namespace MaskAL.Domain.Borsa.Domain.ValueObjects;

public record Fiyat(decimal Deger, string ParaBirimi = "TRY")
{
    public override string ToString() => $"{Deger:N2} {ParaBirimi}";
}

public record YuzdelikDegisim(decimal Deger)
{
    public bool Pozitif => Deger >= 0;
    public string Renk => Pozitif ? "success" : "danger";
    public string Icon => Pozitif ? "arrow-up" : "arrow-down";
    public override string ToString() => $"{(Pozitif ? "+" : "")}{Deger:N2}%";
}

public record HacimBilgisi(long Hacim)
{
    public string Formatted => Hacim switch
    {
        >= 1_000_000_000 => $"{Hacim / 1_000_000_000.0:N1}B",
        >= 1_000_000 => $"{Hacim / 1_000_000.0:N1}M",
        >= 1_000 => $"{Hacim / 1_000.0:N1}K",
        _ => Hacim.ToString("N0")
    };
}

using MaskAL.Domain.Borsa.Domain.ValueObjects;

namespace MaskAL.Domain.Borsa.Domain.Entities;

public class Hisse
{
    public string Sembol { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Sektor { get; set; } = "";
    public Fiyat GuncelFiyat { get; set; } = new(0);
    public Fiyat AcilisFiyati { get; set; } = new(0);
    public Fiyat GunlukYuksek { get; set; } = new(0);
    public Fiyat GunlukDusuk { get; set; } = new(0);
    public YuzdelikDegisim Degisim { get; set; } = new(0);
    public HacimBilgisi Hacim { get; set; } = new(0);
    public DateTime SonGuncelleme { get; set; } = DateTime.Now;
}

public class PiyasaVerisi
{
    public List<Hisse> Hisseler { get; set; } = new();
    public DateTime VeriZamani { get; set; } = DateTime.Now;
    public int ToplamHisse => Hisseler.Count;
}

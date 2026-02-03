using System;

namespace MaskAL.EventPlatform.ReplayEngine.ReplayPolicies;

public class ReplayPolicy
{
    public string ReplayJobId { get; set; } = Guid.NewGuid().ToString();

    // Hangi tarihten itibaren verileri tekrar oynatacağız?
    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    // Oynatma hızı (1x = Gerçek zamanlı, 10x = 10 kat hızlı)
    public double PlaybackSpeed { get; set; } = 1.0;

    // Replay sırasında üretilen eventler canlı sistemi etkilemesin diye
    // topic sonuna eklenen ek (Suffix). Örn: "market.trade.executed.REPLAY"
    public string TopicSuffix { get; set; } = ".REPLAY";

    public bool IsActive { get; set; } = true;
}
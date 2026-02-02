namespace MaskAL.Regulation.RiskWarningSystem.CoolDownMechanism;
public class TradingMola { 
    public bool IsMolaRequired(int hourlyTradeCount) => hourlyTradeCount > 100;
    public void TriggerMola(string userId) { /* İşlem kilitleme logic */ }
}

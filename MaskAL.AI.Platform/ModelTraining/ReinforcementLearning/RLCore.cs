
namespace MaskAL.AI.Platform.ModelTraining.ReinforcementLearning;
public class TradingAgent { public string AgentId { get; set; } = "AlphaZero_v1"; }
public class RewardFunctions { public double CalculateReward(double pnl) => pnl > 0 ? 1.0 : -1.0; }
public class PolicyNetworks { }

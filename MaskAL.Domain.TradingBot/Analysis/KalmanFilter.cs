namespace MaskAL.Domain.TradingBot.Analysis;

/// <summary>
/// Kalman Filtresi - Gürültülü piyasa verilerinden temiz trend tahmini üretir.
/// </summary>
public class KalmanFilter
{
    private decimal _q = 0.0001m; // Process noise
    private decimal _r = 0.01m;   // Measurement noise
    private decimal _x = 0;       // Estimated value
    private decimal _p = 1;       // Error covariance
    private decimal _k = 0;       // Kalman gain

    public KalmanFilter(decimal q = 0.0001m, decimal r = 0.01m)
    {
        _q = q;
        _r = r;
    }

    /// <summary>
    /// Yeni bir değer ile filtreyi güncelle ve tahmini döndür
    /// </summary>
    public decimal Update(decimal measurement)
    {
        if (_x == 0) _x = measurement;

        // Prediction update
        _p = _p + _q;

        // Measurement update (Bayesian weight integration)
        _k = _p / (_p + _r);
        _x = _x + _k * (measurement - _x);
        _p = (1 - _k) * _p;

        return _x;
    }
    
    /// <summary>
    /// Outlier (Aykırı Değer) tespiti ve Bayesian Ağırlıklandırmalı Güncelleme
    /// </summary>
    public decimal UpdateRobust(decimal measurement, decimal outlierScore)
    {
        // Outlier score yüksekse (1'e yakınsa), measurement noise 'r' değerini artırıyoruz (omegak -> 0)
        // Bu sayede filtre ölçüme daha az, kendi tahminine (state) daha fazla güvenir.
        decimal adaptiveR = _r * (1 + (outlierScore * 100)); 
        
        _p = _p + _q;
        _k = _p / (_p + adaptiveR);
        _x = _x + _k * (measurement - _x);
        _p = (1 - _k) * _p;

        return _x;
    }
}

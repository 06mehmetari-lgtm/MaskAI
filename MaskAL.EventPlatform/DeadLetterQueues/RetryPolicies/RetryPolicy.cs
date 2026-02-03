using System;

namespace MaskAL.EventPlatform.DeadLetterQueues.RetryPolicies;

public class RetryPolicy
{
    // Maksimum deneme sayısı
    public int MaxRetryCount { get; set; } = 3;

    // Denemeler arası bekleme süresi (Exponential Backoff)
    // 1. deneme: 2sn, 2. deneme: 4sn, 3. deneme: 8sn...
    public TimeSpan InitialInterval { get; set; } = TimeSpan.FromSeconds(2);
    public double Multiplier { get; set; } = 2.0;

    /// <summary>
    /// Hangi hatalarda tekrar deneyelim?
    /// </summary>
    public bool ShouldRetry(Exception ex)
    {
        // Geçici hatalarda (Timeout, Network) tekrar dene.
        if (ex is TimeoutException || ex is System.Net.Sockets.SocketException)
            return true;

        // Mantık hatalarında (NullReference vb.) deneme, direkt DLQ'ya at.
        return false;
    }
}
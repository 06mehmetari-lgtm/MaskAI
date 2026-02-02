namespace MaskAL.Regulation.LegalArchiving.ImmutableStorage;

public interface IImmutableStore
{
    // Interface ismini ve parametrelerini standartlaştırıyoruz
    void SaveEvidence(string referenceId, byte[] payload);
}
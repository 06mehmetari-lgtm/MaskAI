
namespace MaskAL.DataPlatform.DataEncryption.KeyManagement;
public interface IKeyProvider { byte[] GetActiveKey(string keyId); void RotateKey(string keyId); }

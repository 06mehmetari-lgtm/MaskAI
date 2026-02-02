namespace MaskAL.Regulation.KVKK.DataClassification;
public enum DataCategory { Public, Internal, Confidential, PersonalData }
public class DataClassifier { public DataCategory GetCategory(string fieldName) => DataCategory.PersonalData; }

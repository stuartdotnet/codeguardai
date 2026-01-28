namespace CodeGuardAI.Core.Models;

public enum SecurityCategory
{
    Injection,
    AuthenticationAuthorizarion,
    SensitiveDataExposure,
    XmlExternalEntities,
    BrokenAccessControl,
    SecurityMisconfiguration,
    CrossSiteScripting,
    InsecureDeserialization,
    KnownVulnerabilities,
    InsufficientLogging
}

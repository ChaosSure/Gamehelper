namespace Shared.UpdateSecurity
{
    /// <summary>
    ///     RSA public key for manifest.sig verification.
    ///     Regenerate via scripts/ensure-update-signing-key.ps1
    /// </summary>
    internal static class UpdateSigningPublicKey
    {
        internal const string Pem = @"-----BEGIN PUBLIC KEY-----
MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAzOkfdFmlKCr3Fgx3NYJKSu0DucJhoOg4
4jWd3XMFgarMAC8SnYaF/grTSEhsudo/rieoE6HuDFz5bVjs9HdWjOB0ptDcGxhwc9fEoYJk1oud
lwXY0qftX8UvPC7SI1zNQFJCN7MgsSAg4j6QViaxT2x49U4WY+BThGHXPXwfbIgOHVc0l/B3gywm
6jxgewkfRjEHTcKXoqBXaAiCnMYctKUmwWOcsZ/rqV4J2T4FBzar3OsM7/Q+xbMOkB+g4nS2w4PL
yraHqP8+Y5wiqtmwzxHHPVod8rFhxTs1y8HY2/i0iFwg0mL1q5MPKO1jDTjubriU7T7CV07aDcAc
N0nhGQIDAQAB
-----END PUBLIC KEY-----";
    }
}
using System.Security.Cryptography;

namespace DevexpressXAFBlazorOtp.Module.Utilities;

public static class CodeGenerateHelper {
    public static string GenerateCode() {
        return RandomNumberGenerator.GetInt32(10000, 100000).ToString();
    }
}

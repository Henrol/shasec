namespace Shasec.Common;

public static class Constants
{
    public const string ApiBaseUrl = "/api";
    
    public const string SecretsEndpoint = $"{ApiBaseUrl}/secrets";
    
    public const string AuthEndpoint = $"{ApiBaseUrl}/auth";
    
    public const string AdminEndpoint = $"{ApiBaseUrl}/admin";
    
    // Default lifetime values (in minutes)
    public const int DefaultSecretLifetimeMinutes = 60;
    public const int MinSecretLifetimeMinutes = 1;
    public const int MaxSecretLifetimeMinutes = 10080; // 7 days
    
    // Default warning threshold
    public const int DefaultReadWarningThreshold = 100;
    
    // Supported languages
    public static readonly string[] SupportedLanguages = { "en", "sv", "de", "fr" };
    public const string DefaultLanguage = "en";
    
    // Content types
    public const string ContentTypeText = "text";
    public const string ContentTypeFile = "file";
    
    // OIDC
    public const string OidcAzureEntra = "AzureEntra";
    
    // Authentication
    public const string BearerScheme = "Bearer";

    public static class ErrorMessages
    {
        public const string SecretNotFound = "Secret not found or has expired";
        public const string SecretExpired = "This secret has expired";
        public const string InvalidPassword = "Invalid password";
        public const string AccessDenied = "Access denied. Your IP address is not authorized";
        public const string TooManyReads = "This secret has been accessed unusually many times. It may be compromised";
        public const string Unauthorized = "Unauthorized. Please login";
        public const string Forbidden = "Forbidden. You don't have permission";
        public const string InvalidInput = "Invalid input data";
        public const string ServerError = "An error occurred. Please try again later";
    }

    public static class SuccessMessages
    {
        public const string SecretCreated = "Secret created successfully";
        public const string SecretDeleted = "Secret deleted successfully";
        public const string LoginSuccess = "Login successful";
        public const string LogoutSuccess = "Logout successful";
        public const string PasswordVerified = "Password verified";
    }
}

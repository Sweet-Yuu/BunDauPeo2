namespace BunDauPeo.Rules
{
    // Hằng công khai của OAuth app itch.io (không phải bí mật; itch.io không cấp client secret cho code flow).
    // Để trống đến khi user đăng ký OAuth app (D-021, spec mục 15); trống thì server trả ItchLoginStatus.Unavailable.
    public static class ItchConfig
    {
        public const string ClientId = "";
        public const string RedirectUri = "";
        public const string AuthorizeUrl = "https://itch.io/user/oauth";

        public static bool IsConfigured => ClientId.Length > 0 && RedirectUri.Length > 0;
    }
}

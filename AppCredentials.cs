namespace SomaMetalTray;

// This app's own registered Discord/fanart.tv application identifiers
// - these identify "SomaMetalTray" itself to each service (and, for
// fanart.tv, just grant read-only public metadata lookup); they are not
// secrets that grant access to any user's account.
public static class AppCredentials
{
    // A separate Discord application from DeathFmTray's, registered for this
    // app's own Rich Presence branding.
    public const string DiscordClientId = "1552700589258051764";
    public const string DiscordDefaultImageKey = "logo";

    public const string FanArtTvApiKey = "59bdff2eec5ce0747c1a0daa6ef89ce0";
}

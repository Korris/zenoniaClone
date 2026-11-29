using System;
using ZenoniaProto.Rpg;

namespace ZenoniaProto.Api
{
    // JsonUtility DTOs for server-api (server-api/README.md). Field names are the wire names; do not rename.

    [Serializable] public class RegisterRequest { public string username, email, password; }
    [Serializable] public class LoginRequest { public string login, password; } // login = username or email
    [Serializable] public class RefreshRequest { public string refreshToken; }
    [Serializable] public class PasswordResetRequest { public string email; }
    /// <summary>The whole answer of a call that only says it worked.</summary>
    [Serializable] public class ApiOk { public bool ok = true; }

    [Serializable] public class ApiUser { public string id, username, email; }

    /// <summary>Response of /auth/register, /auth/login and /auth/refresh.</summary>
    [Serializable]
    public class AuthResponse
    {
        public ApiUser user;
        public string accessToken, refreshToken;
        public int expiresIn; // access token lifetime, seconds
    }

    /// <summary>Row of GET /characters (no inventory).</summary>
    [Serializable]
    public class CharacterSummary
    {
        public string id, name, classId, mapId, createdAt;
        public int level, rev;
        /// <summary>Place on the character select screen (0..MaxCharacters-1); -1 = an older server that sends none (the list then fills free places in order).</summary>
        public int slot = -1;
        public bool online;
        /// <summary>The saved look (state.appearance). Absent for a hero that never chose: JsonUtility then fills zeros with stored = false, so read it through CharacterAppearanceData.Sanitize.</summary>
        public CharacterAppearanceData appearance;
    }

    [Serializable] public class CharacterListResponse { public CharacterSummary[] characters; }

    /// <summary>POST /characters without a look (the name-hash default applies).</summary>
    [Serializable] public class CreateCharacterRequest { public string name, classId; public int slot; } // slot: the empty slot picked on the character select screen (an older server ignores it)
    /// <summary>POST /characters with the look picked on the creation screen (server-api createAppearanceSchema: both colours chosen, no hat). A separate type: JsonUtility always writes a nested object.</summary>
    [Serializable] public class CreateCharacterWithLookRequest { public string name, classId; public int slot; public CreateAppearance appearance; }
    [Serializable] public class CreateAppearance { public int hairStyle, hairColorIndex, outfitColorIndex, faceStyle, eyeColorIndex = -1; } // face / eye colour: 29/11 (an older server-api refuses them: strict schema)

    /// <summary>Summary plus the full persisted state (SaveData shape, same JSON as the offline save).</summary>
    [Serializable]
    public class CharacterDetail
    {
        public string id, name, classId, mapId, createdAt;
        public int level, rev;
        public bool online;
        public SaveData state;
    }

    [Serializable] public class CharacterDetailResponse { public CharacterDetail character; }

    /// <summary>Response of POST /characters/:id/enter: what the zone Hello needs.</summary>
    [Serializable]
    public class EnterResponse
    {
        public string ticket, zoneId, zoneHost;
        public int zonePort, expiresIn; // ticket is single use and valid for expiresIn seconds (60)
    }

    /// <summary>Error envelope { "error": { "code", "message" } }.</summary>
    [Serializable] public class ApiErrorEnvelope { public ApiErrorInfo error; }
    [Serializable] public class ApiErrorInfo { public string code, message; }

    /// <summary>The same envelope for a validation_error, whose details are a list. Other errors have an object there, so this is only read for that code.</summary>
    [Serializable] public class ApiValidationEnvelope { public ApiValidationInfo error; }
    [Serializable] public class ApiValidationInfo { public ApiValidationDetail[] details; }
    [Serializable] public class ApiValidationDetail { public string path, message; }

    /// <summary>Stable error codes the UI may branch on (anything else: show the message).</summary>
    public static class ApiErrorCodes
    {
        public const string Network = "network";            // client side: no connection / timeout
        public const string NotLoggedIn = "not_logged_in";    // client side: no tokens
        public const string BadResponse = "bad_response";     // client side: unreadable body
        public const string InvalidCredentials = "invalid_credentials";
        public const string UsernameTaken = "username_taken";
        public const string EmailTaken = "email_taken";
        public const string ValidationError = "validation_error";
        public const string RateLimited = "rate_limited";     // also account lockout
        public const string NameTaken = "name_taken";
        public const string ClassTaken = "class_taken"; // servers before 2026-11-12 (one hero per class)
        public const string SlotsFull = "slots_full";
        public const string SlotTaken = "slot_taken";
        public const string AlreadyOnline = "already_online";
        public const string CharacterOnline = "character_online"; // delete refused: the character holds a live session
        public const string NotFound = "not_found";
        public const string InvalidRefreshToken = "invalid_refresh_token";
    }
}

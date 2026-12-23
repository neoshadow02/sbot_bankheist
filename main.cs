using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    // =========================================================================
    // CONSTANTS & MODELS
    // =========================================================================
    private const string ScriptVersion = "3.1.0";
    private const string LogTag = "[Bankheist]";
    private const string BuiltDevSha = ""; // Set during dev build/export (7-40 hex chars); empty on stable releases
    private const string DefaultUpdateChannel = "stable";
    private const bool RequireSha256Verification = true; // Strict supply-chain integrity check against SHA256SUMS
    private const string GitHubRepoOwner = "neoshadow02";
    private const string GitHubRepoName = "sbot_bankheist";
    private const string GitHubRepoUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName;
    private const string GitHubLatestReleaseUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases/latest";
    private const string GitHubDevCommitUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/commits/dev";
    private const string GitHubReleasesFallbackUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases/latest";
    private const string GitHubDevBranchUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/tree/dev";
    private const string GitHubDevCommitsListUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/commits?sha=dev&per_page=15";
    private const string GitHubReleasesListUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases?per_page=10";
    private const string GitHubDevCommitsWebUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/commits/dev";
    private const string GitHubReleasesWebUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases";
    private const string GitHubReleaseUrlPrefix = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/";
    private const string GitHubRawFileUrlTemplate = "https://raw.githubusercontent.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/{0}/{1}";
    private const int MaxChangelogJsonBytes = 512 * 1024;

    private const string PluginsRootFolderName = "plugins";
    private const string PluginUpdatesFolderName = "updates";
    private const string PluginDataFolderName = "data";
    private const string PluginAssetsFolderName = "assets";
    private const string PluginAudioFolderName = "audio";
    private const string RelativeAudioPrefix = @".\data\assets\audio\";
    private const string DefaultSoundStartFile = "01_sfx_start_lobby.mp3";
    private const string DefaultSoundAbortFile = "02_sfx_abort.mp3";
    private const string DefaultSoundSuccessFile = "03_sfx_successful.mp3";
    private const string DefaultSoundPartialFile = "04_sfx_partially_successful.mp3";
    private const string DefaultSoundFailedFile = "05_sfx_failed.mp3";
    private const string DefaultSoundBgmWaitingFile = "06_bgm_waiting_for_start.mp3";
    private const string DefaultSoundBgmHeistFile = "07_bgm_while_the_heist.mp3";
    private const string DefaultSoundBgmGetawayFile = "08_bgm_while_getaway.mp3";
    private const string PluginBackupsFolderName = "backups";
    private const string PluginSettingsFileName = "settings.json";
    private const string PluginReadmeLinkFileName = "readme.lnk";
    private const string PluginReadmeUrlFallbackFileName = "readme.url";
    private const string GitHubTokenFileName = "github_token.txt";
    private const string StreamElementsJwtFileName = "streamelements_jwt.txt";
    private const string GitHubTokenEnvVar = "SBOT_BANKHEIST_GITHUB_TOKEN";
    private const string Sha256SumsFileName = "SHA256SUMS";

    private const int MaxSettingsBackups = 10;
    private const int UpdateCheckIntervalHours = 24;
    private const int ManualUpdateCooldownSeconds = 15;
    private const int UpdateCheckTimeoutMs = 8000;
    private const int UpdateDownloadTimeoutMs = 15000;
    private const int MaxChatMessageLength = 490;
    private const int MaxReleaseJsonBytes = 512 * 1024;             // 512 KB
    private const int MaxSha256SumsBytes = 64 * 1024;               // 64 KB
    private const int MaxImportDownloadBytes = 2 * 1024 * 1024;     // 2 MB
    private const int MaxImportDecompressedBytes = 4 * 1024 * 1024; // 4 MB (zip-bomb protection)

    private const string DefaultCommand = "!heist";
    private const string DefaultJoinTimerName = "[Bankheist] - Timer - Join";
    private const string DefaultCooldownTimerName = "[Bankheist] - Timer - Cooldown";
    private const string DefaultJoinTimerGuid = "0d960e11-bfcd-4ed0-8401-84057c32accb";
    private const string DefaultCooldownTimerGuid = "f9aca711-29c1-4dda-bb56-db62f88a9064";

    private const string GlobalPrefix = "sbot_bankheist_";
    private const string LegacyGlobalPrefix = "heist_";
    private const string VarHeistActive = GlobalPrefix + "active";
    private const string VarHeistExecuting = GlobalPrefix + "executing";
    private const string VarCooldownActive = GlobalPrefix + "cooldown_active";
    private const string VarParticipants = GlobalPrefix + "participants";
    private const string VarStartTimeIso = GlobalPrefix + "start_time_iso";
    private const string VarLastRunIso = GlobalPrefix + "last_run_iso";
    private const string VarUsedCommand = GlobalPrefix + "used_command";
    private const string VarLanguage = GlobalPrefix + "language";
    private const string VarWordPoints = GlobalPrefix + "word_points";
    private const string VarScriptVersion = GlobalPrefix + "script_version";
    private const string VarLatestVersion = GlobalPrefix + "latest_version";
    private const string VarUpdateAvailable = GlobalPrefix + "update_available";
    private const string VarLastUpdateCheckIso = GlobalPrefix + "last_update_check_iso";
    private const string VarLastManualUpdateIso = GlobalPrefix + "last_manual_update_iso";
    private const string VarUpdateChannel = GlobalPrefix + "update_channel";
    private const string VarInstalledDevSha = GlobalPrefix + "installed_dev_sha";
    private const string VarLastDownloadedDevSha = GlobalPrefix + "last_downloaded_dev_sha";
    private const string VarLatestDevSha = GlobalPrefix + "latest_dev_sha";

    private const string RoleBroadcaster = "broadcaster";
    private const string RoleMod = "mod";
    private const string RoleVip = "vip";
    private const string RoleUser = "user";

    private static readonly object StateLock = new object();
    private static readonly object SettingsLock = new object();
    private static readonly object UiLock = new object();
    private static readonly object RngLock = new object();
    private static readonly Random Rng = new Random();
    private static volatile bool HeistAbortRequested = false;

    private static BankheistSettings CachedSettings;
    private static DateTime CachedSettingsWriteUtc = DateTime.MinValue;
    private static string CachedSettingsPath = "";
    private static Window ActiveSettingsWindow;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(200);

    private static readonly Regex StrictTagNameRegex = new Regex(
        @"^[vV]?\d+\.\d+(?:\.\d+){0,2}(?:-[0-9A-Za-z.-]+)?$",
        RegexOptions.Compiled,
        RegexTimeout);

    private static readonly Regex StrictCleanVersionRegex = new Regex(
        @"^\d+\.\d+(?:\.\d+){0,2}$",
        RegexOptions.Compiled,
        RegexTimeout);

    private static readonly Regex StrictCommitShaRegex = new Regex(
        @"^[0-9a-fA-F]{7,64}$",
        RegexOptions.Compiled,
        RegexTimeout);

    private static readonly Regex StrictUpdateFolderRegex = new Regex(
        @"^(?:\d+\.\d+(?:\.\d+){0,2}|dev-[0-9a-fA-F]{7,12})$",
        RegexOptions.Compiled,
        RegexTimeout);

    private static readonly string[] MessageKeys = new string[]
    {
        "heistMsgSetupStarted", "heistMsgSetupCompleted", "heistMsgSetupDenied",
        "heistMsgStart", "heistMsgJoined", "heistMsgReminder",
        "heistMsgNotEnoughPoints", "heistMsgInvalidBet", "heistMsgCooldown",
        "heistMsgAlreadyIn", "heistMsgNotEnoughPlayers", "heistMsgProgress", "heistMsgGetaway",
        "heistMsgSuccess", "heistMsgPartial", "heistMsgFailed",
        "heistMsgStatusActive", "heistMsgStatusCooldown", "heistMsgStatusIdle",
        "heistMsgNobodySurvivors", "heistMsgNobodyCaught", "heistMsgPointsApiError",
        "heistMsgStatusNotJoined",
        "heistMsgUpdateAvailable", "heistMsgUpdateUpToDate", "heistMsgUpdateCheckFailed", "heistMsgUpdateDenied",
        "heistMsgUpdateDownloadSuccess", "heistMsgUpdateDownloadFileOnly", "heistMsgUpdateDownloadFailed", "heistMsgUpdateDownloadDenied"
    };

    private sealed class HeistParticipant
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public long Bet { get; set; }
        public string Role { get; set; }
    }

    private sealed class BankheistSettings
    {
        public BankheistSettings()
        {
            SoundsEnabled = true;
            SoundSfxVolume = 80;
            SoundBgmVolume = 40;
            SurvivalBonusStepPlayers = 1;
        }

        public int SchemaVersion { get; set; }
        public string PointsSystem { get; set; }
        public string PointsVariable { get; set; }
        public long DefaultPoints { get; set; }
        public string StreamElementsChannelId { get; set; }
        public int PointsApiTimeoutMs { get; set; }
        public string WordPoints { get; set; }

        public long MinBet { get; set; }
        public long MaxBet { get; set; }
        public int MinParticipants { get; set; }
        public double WinMultiplier { get; set; }
        public int JoinTime { get; set; }
        public int HeistDuration { get; set; }
        public int GetawayDuration { get; set; }
        public int Cooldown { get; set; }

        public int ChanceBroadcaster { get; set; }
        public int ChanceMod { get; set; }
        public int ChanceVip { get; set; }
        public int ChanceUser { get; set; }
        public double SurvivalBonusPerStep { get; set; }
        public int SurvivalBonusStepPlayers { get; set; }

        public bool SoundsEnabled { get; set; }
        public int SoundSfxVolume { get; set; }
        public int SoundBgmVolume { get; set; }
        public string SoundStart { get; set; }
        public string SoundAbort { get; set; }
        public string SoundSuccess { get; set; }
        public string SoundPartial { get; set; }
        public string SoundFailed { get; set; }
        public string SoundBgmWaiting { get; set; }
        public string SoundBgmHeist { get; set; }
        public string SoundBgmGetaway { get; set; }

        public string JoinTimerId { get; set; }
        public string CooldownTimerId { get; set; }
        public bool DebugApiErrors { get; set; }

        public string Language { get; set; }
        public Dictionary<string, string> CustomMessages { get; set; }

        public string UpdateChannel { get; set; }
        public bool CheckForUpdates { get; set; }
        public bool UpdateNotifyChat { get; set; }

        public static BankheistSettings CreateDefaults()
        {
            return new BankheistSettings
            {
                SchemaVersion = 1,
                PointsSystem = "streamerbot",
                PointsVariable = "points",
                DefaultPoints = 1000,
                StreamElementsChannelId = "",
                PointsApiTimeoutMs = 7000,
                WordPoints = "Rupees",
                MinBet = 50,
                MaxBet = 2000,
                MinParticipants = 1,
                WinMultiplier = 1.8,
                JoinTime = 120,
                HeistDuration = 0,
                GetawayDuration = 0,
                Cooldown = 600,
                ChanceBroadcaster = 95,
                ChanceMod = 80,
                ChanceVip = 70,
                ChanceUser = 50,
                SurvivalBonusPerStep = 0.0,
                SurvivalBonusStepPlayers = 1,
                SoundsEnabled = true,
                SoundSfxVolume = 80,
                SoundBgmVolume = 40,
                SoundStart = RelativeAudioPrefix + DefaultSoundStartFile,
                SoundAbort = RelativeAudioPrefix + DefaultSoundAbortFile,
                SoundSuccess = RelativeAudioPrefix + DefaultSoundSuccessFile,
                SoundPartial = RelativeAudioPrefix + DefaultSoundPartialFile,
                SoundFailed = RelativeAudioPrefix + DefaultSoundFailedFile,
                SoundBgmWaiting = RelativeAudioPrefix + DefaultSoundBgmWaitingFile,
                SoundBgmHeist = RelativeAudioPrefix + DefaultSoundBgmHeistFile,
                SoundBgmGetaway = RelativeAudioPrefix + DefaultSoundBgmGetawayFile,
                JoinTimerId = DefaultJoinTimerGuid,
                CooldownTimerId = DefaultCooldownTimerGuid,
                DebugApiErrors = false,
                Language = "",
                CustomMessages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
                UpdateChannel = DefaultUpdateChannel,
                CheckForUpdates = true,
                UpdateNotifyChat = true
            };
        }

        public BankheistSettings Clone()
        {
            var copy = new BankheistSettings
            {
                SchemaVersion = SchemaVersion,
                PointsSystem = PointsSystem,
                PointsVariable = PointsVariable,
                DefaultPoints = DefaultPoints,
                StreamElementsChannelId = StreamElementsChannelId,
                PointsApiTimeoutMs = PointsApiTimeoutMs,
                WordPoints = WordPoints,
                MinBet = MinBet,
                MaxBet = MaxBet,
                MinParticipants = MinParticipants,
                WinMultiplier = WinMultiplier,
                JoinTime = JoinTime,
                HeistDuration = HeistDuration,
                GetawayDuration = GetawayDuration,
                Cooldown = Cooldown,
                ChanceBroadcaster = ChanceBroadcaster,
                ChanceMod = ChanceMod,
                ChanceVip = ChanceVip,
                ChanceUser = ChanceUser,
                SurvivalBonusPerStep = SurvivalBonusPerStep,
                SurvivalBonusStepPlayers = SurvivalBonusStepPlayers,
                SoundsEnabled = SoundsEnabled,
                SoundSfxVolume = SoundSfxVolume,
                SoundBgmVolume = SoundBgmVolume,
                SoundStart = SoundStart,
                SoundAbort = SoundAbort,
                SoundSuccess = SoundSuccess,
                SoundPartial = SoundPartial,
                SoundFailed = SoundFailed,
                SoundBgmWaiting = SoundBgmWaiting,
                SoundBgmHeist = SoundBgmHeist,
                SoundBgmGetaway = SoundBgmGetaway,
                JoinTimerId = JoinTimerId,
                CooldownTimerId = CooldownTimerId,
                DebugApiErrors = DebugApiErrors,
                Language = Language,
                CustomMessages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
                UpdateChannel = UpdateChannel,
                CheckForUpdates = CheckForUpdates,
                UpdateNotifyChat = UpdateNotifyChat
            };
            if (CustomMessages != null)
            {
                foreach (var kvp in CustomMessages)
                    copy.CustomMessages[kvp.Key] = kvp.Value;
            }
            return copy;
        }
    }

    private sealed class UpdateCheckResult
    {
        public bool Success { get; set; }
        public string Channel { get; set; }
        public string CurrentVersion { get; set; }
        public string RemoteVersion { get; set; }
        public string TagOrRef { get; set; }
        public string FolderName { get; set; }
        public string RemoteSha { get; set; }
        public bool UpdateAvailable { get; set; }
        public bool IsDowngrade { get; set; }
        public string ReleaseUrl { get; set; }
        public string Message { get; set; }
    }

    private sealed class UpdateDownloadResult
    {
        public bool Success { get; set; }
        public bool UpToDate { get; set; }
        public bool CopiedToClipboard { get; set; }
        public string Channel { get; set; }
        public string TargetVersion { get; set; }
        public string FileKind { get; set; }
        public string FilePath { get; set; }
        public string ReleaseUrl { get; set; }
        public string Message { get; set; }
    }

    // =========================================================================
    // ENTRY POINT 1: CHAT COMMAND
    private bool IsDebugModeEnabled()
    {
        try
        {
            string dbg = GetConfigString("heistDebugApiErrors", "false").Trim().ToLowerInvariant();
            return dbg == "true" || dbg == "1" || dbg == "yes" || dbg == "on";
        }
        catch { return false; }
    }

    private void LogDebug(string message)
    {
        if (string.IsNullOrEmpty(message) || !IsDebugModeEnabled()) return;
        try { CPH.LogInfo($"{LogTag} [DEBUG] {SanitizeLogText(message)}"); } catch { }
    }

    // =========================================================================
    public bool Execute()
    {
        string usedCommand = GetArgString("command");
        if (string.IsNullOrEmpty(usedCommand))
            usedCommand = DefaultCommand;

        string usedCommandLower = usedCommand.ToLowerInvariant();
        string rawInput = GetArgString("rawInput").ToLowerInvariant();
        string[] inputTokens = rawInput.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        string lang = GetLanguage();

        // Sync any settings passed via Sub-Action arguments into persistent globals
        // so timer-triggered methods (ExecuteHeist / ResetCooldown / CheckForUpdate) always see fresh values
        SyncSettingsFromArgs(lang);
        LogDebug($"Execute: cmd='{usedCommand}', user='{GetArgString("user")}', rawInput='{rawInput}', lang='{lang}'");

        // Canonical standalone update commands if bound directly to Execute() (e.g. "!heistGetUpdate", "!heistUpdate")
        if (usedCommandLower.EndsWith("getupdate", StringComparison.Ordinal))
        {
            ParseUpdateDownloadFlags(rawInput, out bool forceCmd, out bool fullCmd, out string channelCmd);
            HandleGetUpdateCommand(usedCommand, lang, forceCmd, fullCmd, channelCmd);
            return true;
        }

        if (usedCommandLower.EndsWith("update", StringComparison.Ordinal))
        {
            if (inputTokens.Length > 0 && (inputTokens[0] == "get" || inputTokens[0] == "getupdate" || inputTokens[0] == "download"))
            {
                ParseUpdateDownloadFlags(rawInput, out bool forceCmdAlias, out bool fullCmdAlias, out string channelCmdAlias);
                HandleGetUpdateCommand(usedCommand, lang, forceCmdAlias, fullCmdAlias, channelCmdAlias);
                return true;
            }

            HandleUpdateCommand(usedCommand, lang);
            return true;
        }

        // Setup trigger
        string statusParam = GetArgString("status").ToLowerInvariant();
        if (statusParam == "setup" || rawInput == "status setup" || rawInput == "setup")
        {
            HandleSetupCommand(usedCommand, lang);
            return true;
        }

        // Subcommand update / version check & download aliases (Broadcaster / Editor test only):
        //   "!heist update", "!heist version", "!heist update get [force] [full] [stable|dev]"
        if (inputTokens.Length > 0 && (inputTokens[0] == "update" || inputTokens[0] == "version"))
        {
            if (inputTokens.Length >= 2 && (inputTokens[1] == "get" || inputTokens[1] == "getupdate" || inputTokens[1] == "download"))
            {
                ParseUpdateDownloadFlags(rawInput, out bool forceAlias, out bool fullAlias, out string channelAlias);
                HandleGetUpdateCommand(usedCommand, lang, forceAlias, fullAlias, channelAlias);
                return true;
            }

            HandleUpdateCommand(usedCommand, lang);
            return true;
        }

        // Subcommand 1-Click Update Download (Broadcaster / Editor test only):
        //   !heist getupdate [force] [full] [stable|dev]
        if (inputTokens.Length > 0 && inputTokens[0] == "getupdate")
        {
            ParseUpdateDownloadFlags(rawInput, out bool forceDownload, out bool fullImport, out string channelDownload);
            HandleGetUpdateCommand(usedCommand, lang, forceDownload, fullImport, channelDownload);
            return true;
        }

        // Automatic cached update check (at most once every 24 hours)
        TryRunScheduledUpdateCheck(usedCommand, lang);

        // Configuration
        string pointsVariable = GetConfigString("heistPointsVariable", "userPoints");
        long defaultPoints = Math.Max(0, GetConfigLong("heistDefaultPoints", 1000));
        long minBet = Math.Max(1, GetConfigLong("heistMinBet", 50));
        long maxBet = Math.Max(minBet, GetConfigLong("heistMaxBet", 10000));
        int joinTimeSeconds = Math.Max(1, GetConfigInt("heistJoinTime", 60));
        int cooldownSeconds = Math.Max(0, GetConfigInt("heistCooldown", 300));

        string joinTimerId = GetConfigString("heistJoinTimerId", "").Trim();

        // Status query
        if (rawInput == "status")
        {
            ProcessStatus(usedCommand, joinTimeSeconds, cooldownSeconds, minBet, maxBet, lang);
            return true;
        }

        // Guard against joining while the heist is already executing (Heist / Getaway phase)
        if (CPH.GetGlobalVar<bool>(VarHeistExecuting, false))
        {
            string msgProgress = Msg("heistMsgProgress", lang);
            if (!string.IsNullOrEmpty(msgProgress))
                SafeSendMessage(msgProgress.Replace("%command%", usedCommand));
            return true;
        }

        // Cooldown check with self-healing if the timer got stuck
        if (TryGetRemainingCooldown(cooldownSeconds, out int remainingCooldown))
        {
            string msgCooldown = Msg("heistMsgCooldown", lang);
            SafeSendMessage(
                msgCooldown
                    .Replace("%cooldown%", remainingCooldown.ToString(CultureInfo.InvariantCulture))
                    .Replace("%command%", usedCommand));
            return true;
        }

        string currentUserId = GetArgString("userId");
        string currentUserName = SanitizeUserName(GetArgString("user"));
        if (string.IsNullOrEmpty(currentUserName) && string.IsNullOrEmpty(currentUserId))
            return true;
        if (string.IsNullOrEmpty(currentUserName))
            currentUserName = SanitizeUserName(currentUserId);

        var participants = LoadParticipants();
        string participantKey = BuildParticipantKey(currentUserId, currentUserName);
        if (participants.ContainsKey(participantKey))
        {
            string msgAlreadyIn = Msg("heistMsgAlreadyIn", lang);
            SafeSendMessage(
                msgAlreadyIn
                    .Replace("%user%", currentUserName)
                    .Replace("%command%", usedCommand));
            return true;
        }

        // Points lookup (HTTP I/O happens outside StateLock)
        long userPoints = GetUserPoints(currentUserId, currentUserName, pointsVariable, defaultPoints);
        if (userPoints < 0)
        {
            string msgPointsApiError = Msg("heistMsgPointsApiError", lang);
            SafeSendMessage(
                msgPointsApiError
                    .Replace("%user%", currentUserName)
                    .Replace("%command%", usedCommand));
            return true;
        }

        // Bet parsing & validation
        long betAmount;
        bool isAllIn = rawInput == "all" || rawInput == "allin";
        if (isAllIn)
        {
            if (userPoints < minBet)
            {
                string msgNotEnoughPoints = Msg("heistMsgNotEnoughPoints", lang);
                SafeSendMessage(
                    msgNotEnoughPoints
                        .Replace("%user%", currentUserName)
                        .Replace("%currentPoints%", userPoints.ToString(CultureInfo.InvariantCulture))
                        .Replace("%command%", usedCommand));
                return true;
            }

            betAmount = Math.Min(userPoints, maxBet);
        }
        else if (!long.TryParse(rawInput, NumberStyles.Integer, CultureInfo.InvariantCulture, out betAmount))
        {
            string msgInvalidBet = Msg("heistMsgInvalidBet", lang);
            SafeSendMessage(
                msgInvalidBet
                    .Replace("%min%", minBet.ToString(CultureInfo.InvariantCulture))
                    .Replace("%max%", maxBet.ToString(CultureInfo.InvariantCulture))
                    .Replace("%command%", usedCommand));
            return true;
        }

        if (betAmount < minBet || betAmount > maxBet)
        {
            string msgInvalidBet = Msg("heistMsgInvalidBet", lang);
            SafeSendMessage(
                msgInvalidBet
                    .Replace("%min%", minBet.ToString(CultureInfo.InvariantCulture))
                    .Replace("%max%", maxBet.ToString(CultureInfo.InvariantCulture))
                    .Replace("%command%", usedCommand));
            return true;
        }

        if (userPoints < betAmount)
        {
            string msgNotEnoughPoints = Msg("heistMsgNotEnoughPoints", lang);
            SafeSendMessage(
                msgNotEnoughPoints
                    .Replace("%user%", currentUserName)
                    .Replace("%currentPoints%", userPoints.ToString(CultureInfo.InvariantCulture))
                    .Replace("%command%", usedCommand));
            return true;
        }

        // Deduct bet through the selected points system (HTTP I/O outside StateLock)
        if (!TryDeductUserPoints(currentUserId, currentUserName, pointsVariable, userPoints, betAmount))
        {
            string msgPointsApiError = Msg("heistMsgPointsApiError", lang);
            SafeSendMessage(
                msgPointsApiError
                    .Replace("%user%", currentUserName)
                    .Replace("%command%", usedCommand));
            return true;
        }

        bool startedNewLobby = false;
        lock (StateLock)
        {
            participants = LoadParticipants();
            participants[participantKey] = new HeistParticipant
            {
                UserId = currentUserId,
                UserName = currentUserName,
                Bet = betAmount,
                Role = GetCurrentUserRole()
            };
            SaveParticipants(participants);

            bool isLobbyActive = CPH.GetGlobalVar<bool>(VarHeistActive, false);
            if (!isLobbyActive)
            {
                CPH.SetGlobalVar(VarHeistActive, true, false);
                CPH.SetGlobalVar(VarStartTimeIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture), false);
                CPH.SetGlobalVar(VarUsedCommand, usedCommand, false);
                startedNewLobby = true;
            }
        }

        if (startedNewLobby)
        {
            HeistAbortRequested = false;
            string msgStart = Msg("heistMsgStart", lang);
            SafeSendMessage(
                msgStart
                    .Replace("%user%", currentUserName)
                    .Replace("%remainingTime%", joinTimeSeconds.ToString(CultureInfo.InvariantCulture))
                    .Replace("%command%", usedCommand));

            PlayConfiguredSfx("heistSoundStart");
            PlayConfiguredBgm("heistSoundBgmWaiting");
            StartTimer(joinTimerId, DefaultJoinTimerName, joinTimeSeconds);
        }
        else
        {
            string msgJoined = Msg("heistMsgJoined", lang);
            SafeSendMessage(
                msgJoined
                    .Replace("%user%", currentUserName)
                    .Replace("%amount%", betAmount.ToString(CultureInfo.InvariantCulture))
                    .Replace("%command%", usedCommand));
        }

        return true;
    }

    // =========================================================================
    // ENTRY POINT 2: METHOD EXECUTE - join timer elapsed
    // =========================================================================
    public bool ExecuteHeist()
    {
        string lang = GetStoredLanguageFast();
        string joinTimerId = GetConfigString("heistJoinTimerId", "").Trim();
        StopTimer(joinTimerId, DefaultJoinTimerName);

        string usedCommand = CPH.GetGlobalVar<string>(VarUsedCommand, false);
        if (string.IsNullOrEmpty(usedCommand))
            usedCommand = DefaultCommand;
        LogDebug($"ExecuteHeist started (cmd='{usedCommand}', lang='{lang}').");

        string pointsVariable = GetConfigString("heistPointsVariable", "userPoints");
        int minParticipants = Math.Max(1, GetConfigInt("heistMinParticipants", 1));
        double winMultiplier = GetConfigDouble("heistWinMultiplier", 1.8);
        if (winMultiplier <= 0)
            winMultiplier = 1.8;

        int cooldownSeconds = Math.Max(0, GetConfigInt("heistCooldown", 300));
        int heistDurationSeconds = Math.Max(0, GetConfigInt("heistHeistDuration", 0));
        int getawayDurationSeconds = Math.Max(0, GetConfigInt("heistGetawayDuration", 0));
        string cooldownTimerId = GetConfigString("heistCooldownTimerId", "").Trim();
        int chanceBroadcaster = ClampPercentage(GetConfigInt("heistChanceBroadcaster", 95));
        int chanceMod = ClampPercentage(GetConfigInt("heistChanceMod", 80));
        int chanceVip = ClampPercentage(GetConfigInt("heistChanceVip", 70));
        int chanceUser = ClampPercentage(GetConfigInt("heistChanceUser", 50));
        double survivalBonusPerStep = ClampSurvivalBonus(GetConfigDouble("heistSurvivalBonusPerStep", 0.0));
        int survivalBonusStepPlayers = Math.Max(1, GetConfigInt("heistSurvivalBonusStepPlayers", 1));

        string nobodySurvivors = Msg("heistMsgNobodySurvivors", lang);
        string nobodyCaught = Msg("heistMsgNobodyCaught", lang);
        string msgPointsApiError = Msg("heistMsgPointsApiError", lang);
        string msgNotEnoughPlayers = Msg("heistMsgNotEnoughPlayers", lang);
        string msgProgress = Msg("heistMsgProgress", lang);
        string msgGetaway = Msg("heistMsgGetaway", lang);
        string msgSuccess = Msg("heistMsgSuccess", lang);
        string msgPartial = Msg("heistMsgPartial", lang);
        string msgFailed = Msg("heistMsgFailed", lang);

        Dictionary<string, HeistParticipant> participants;
        lock (StateLock)
        {
            participants = LoadParticipants();
        }

        if (participants.Count < minParticipants)
        {
            StopBgmAudio();
            PlayConfiguredSfx("heistSoundAbort");

            SafeSendMessage(
                msgNotEnoughPlayers
                    .Replace("%minPlayers%", minParticipants.ToString(CultureInfo.InvariantCulture))
                    .Replace("%command%", usedCommand));

            bool refundError = false;
            foreach (var participant in participants.Values)
            {
                if (participant == null || participant.Bet <= 0)
                    continue;

                DebugLog($"Cancelled. Refunding {participant.Bet} points to {SanitizeLogText(participant.UserName)}...");
                if (!AddUserPoints(participant.UserId, participant.UserName, pointsVariable, participant.Bet))
                    refundError = true;
            }

            if (refundError)
                SafeSendMessage(msgPointsApiError.Replace("%command%", usedCommand));

            ClearLobbyState();
            return true;
        }

        HeistAbortRequested = false;
        CPH.SetGlobalVar(VarHeistExecuting, true, false);
        try
        {
            // Phase 1: Heist
            SafeSendMessage(msgProgress.Replace("%command%", usedCommand));
            PlayConfiguredBgm("heistSoundBgmHeist");
            if (heistDurationSeconds > 0 && !WaitPhaseInterruptible(heistDurationSeconds))
                return true;

            // Phase 2: Getaway
            if (getawayDurationSeconds > 0)
            {
                if (!string.IsNullOrEmpty(msgGetaway))
                    SafeSendMessage(msgGetaway.Replace("%command%", usedCommand));
                PlayConfiguredBgm("heistSoundBgmGetaway");
                if (!WaitPhaseInterruptible(getawayDurationSeconds))
                    return true;
            }

            if (HeistAbortRequested)
                return true;

            StopBgmAudio();

            int validParticipantCount = 0;
            foreach (var p in participants.Values)
            {
                if (p != null && p.Bet > 0)
                    validParticipantCount++;
            }

            double crewBonus = CalculateCrewSurvivalBonus(validParticipantCount, survivalBonusPerStep, survivalBonusStepPlayers);
            var survivors = new List<string>();
            var caught = new List<string>();
            long totalPayout = 0;
            bool payoutError = false;

            foreach (var participant in participants.Values)
            {
                if (participant == null || participant.Bet <= 0)
                    continue;

                int baseChance = GetSurvivalChanceForRole(
                    participant.Role,
                    chanceBroadcaster,
                    chanceMod,
                    chanceVip,
                    chanceUser);
                double effectiveChance = CalculateEffectiveSurvivalChance(
                    baseChance,
                    validParticipantCount,
                    survivalBonusPerStep,
                    survivalBonusStepPlayers);

                string safeUser = SanitizeUserName(participant.UserName);
                double roll = NextRandomPercentDouble();
                if (roll < effectiveChance)
                {
                    long winAmount = CalculatePayout(participant.Bet, winMultiplier);
                    DebugLog($"{SanitizeLogText(safeUser)} ({participant.Role}, {baseChance}% + {crewBonus.ToString("0.##", CultureInfo.InvariantCulture)}% = {effectiveChance.ToString("0.##", CultureInfo.InvariantCulture)}%) WON! Roll: {roll.ToString("0.00", CultureInfo.InvariantCulture)} | Bet: {participant.Bet} | Multiplier: {winMultiplier} | Payout: {winAmount}");

                    if (!AddUserPoints(participant.UserId, participant.UserName, pointsVariable, winAmount))
                    {
                        CPH.LogError($"[Bankheist] Failed to add {winAmount} points to {SanitizeLogText(safeUser)}.");
                        payoutError = true;
                    }

                    survivors.Add(safeUser);
                    totalPayout = SafeAdd(totalPayout, winAmount);
                }
                else
                {
                    DebugLog($"{SanitizeLogText(safeUser)} ({participant.Role}, {baseChance}% + {crewBonus.ToString("0.##", CultureInfo.InvariantCulture)}% = {effectiveChance.ToString("0.##", CultureInfo.InvariantCulture)}%) lost (caught). Roll: {roll.ToString("0.00", CultureInfo.InvariantCulture)} | Bet: {participant.Bet}.");
                    caught.Add(safeUser);
                }
            }

            string survivorsText = survivors.Count > 0 ? string.Join(", ", survivors) : nobodySurvivors;
            string caughtText = caught.Count > 0 ? string.Join(", ", caught) : nobodyCaught;

            string selectedTemplate;
            string outcomeSoundKey;
            if (survivors.Count > 0 && caught.Count == 0)
            {
                selectedTemplate = msgSuccess;
                outcomeSoundKey = "heistSoundSuccess";
            }
            else if (survivors.Count > 0 && caught.Count > 0)
            {
                selectedTemplate = msgPartial;
                outcomeSoundKey = "heistSoundPartial";
            }
            else
            {
                selectedTemplate = msgFailed;
                outcomeSoundKey = "heistSoundFailed";
            }

            string finalMsg = selectedTemplate
                .Replace("%survivors%", survivorsText)
                .Replace("%caught%", caughtText)
                .Replace("%payout%", totalPayout.ToString(CultureInfo.InvariantCulture))
                .Replace("%command%", usedCommand);

            PlayConfiguredSfx(outcomeSoundKey);
            SafeSendMessage(finalMsg);
            if (payoutError)
                SafeSendMessage(msgPointsApiError.Replace("%command%", usedCommand));

            ClearLobbyState();

            if (cooldownSeconds > 0)
            {
                lock (StateLock)
                {
                    CPH.SetGlobalVar(VarCooldownActive, true, false);
                    CPH.SetGlobalVar(VarLastRunIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture), true);
                }
                StartTimer(cooldownTimerId, DefaultCooldownTimerName, cooldownSeconds);
            }
            else
            {
                ResetCooldownInternal(false);
            }
        }
        finally
        {
            CPH.SetGlobalVar(VarHeistExecuting, false, false);
        }

        return true;
    }

    // =========================================================================
    // ENTRY POINT 3: METHOD EXECUTE - cooldown timer elapsed
    // =========================================================================
    public bool ResetCooldown()
    {
        return ResetCooldownInternal(true);
    }

    private bool ResetCooldownInternal(bool announce)
    {
        lock (StateLock)
        {
            CPH.SetGlobalVar(VarCooldownActive, false, false);
        }
        string cooldownTimerId = GetConfigString("heistCooldownTimerId", "").Trim();
        StopTimer(cooldownTimerId, DefaultCooldownTimerName);

        if (announce)
        {
            string lang = GetStoredLanguageFast();
            string usedCommand = CPH.GetGlobalVar<string>(VarUsedCommand, false);
            if (string.IsNullOrEmpty(usedCommand))
                usedCommand = DefaultCommand;

            long minBet = Math.Max(1, GetConfigLong("heistMinBet", 50));
            long maxBet = Math.Max(minBet, GetConfigLong("heistMaxBet", 10000));
            string msgReminder = Msg("heistMsgReminder", lang);
            if (!string.IsNullOrEmpty(msgReminder))
            {
                SafeSendMessage(
                    msgReminder
                        .Replace("%command%", usedCommand)
                        .Replace("%min%", minBet.ToString(CultureInfo.InvariantCulture))
                        .Replace("%max%", maxBet.ToString(CultureInfo.InvariantCulture)));
            }
        }

        return true;
    }

    // =========================================================================
    // ENTRY POINT 4: METHOD EXECUTE - Streamer.bot Started (optional)
    // =========================================================================
    public bool CheckForUpdate()
    {
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            if (!IsConfigBoolTrue("heistCheckForUpdates", true))
                return true;

            string usedCommand = CPH.GetGlobalVar<string>(VarUsedCommand, false);
            if (string.IsNullOrEmpty(usedCommand))
                usedCommand = DefaultCommand;

            RunUpdateCheck(usedCommand, lang, isManualCommand: false);
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] Error in CheckForUpdate: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    // =========================================================================
    // ENTRY POINT 5: METHOD EXECUTE - Manual Update Check (optional standalone)
    // =========================================================================
    public bool CheckUpdateManual()
    {
        try
        {
            string usedCommand = GetArgString("command");
            if (string.IsNullOrEmpty(usedCommand))
                usedCommand = CPH.GetGlobalVar<string>(VarUsedCommand, false);
            if (string.IsNullOrEmpty(usedCommand))
                usedCommand = DefaultCommand;

            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);

            string rawInput = GetArgString("rawInput").ToLowerInvariant();
            string[] tokens = rawInput.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length > 0 && (tokens[0] == "get" || tokens[0] == "getupdate" || tokens[0] == "download"))
            {
                ParseUpdateDownloadFlags(rawInput, out bool forceDownload, out bool fullImport, out string channelOverride);
                HandleGetUpdateCommand(usedCommand, lang, forceDownload, fullImport, channelOverride);
                return true;
            }

            HandleUpdateCommand(usedCommand, lang);
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] Error in CheckUpdateManual: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    // =========================================================================
    // ENTRY POINT 6: METHOD EXECUTE - 1-Click Update Download (optional standalone)
    // =========================================================================
    public bool DownloadUpdate()
    {
        try
        {
            string usedCommand = GetArgString("command");
            if (string.IsNullOrEmpty(usedCommand))
                usedCommand = CPH.GetGlobalVar<string>(VarUsedCommand, false);
            if (string.IsNullOrEmpty(usedCommand))
                usedCommand = DefaultCommand;

            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            ParseUpdateDownloadFlags(GetArgString("rawInput"), out bool forceDownload, out bool fullImport, out string channelOverride);
            HandleGetUpdateCommand(usedCommand, lang, forceDownload, fullImport, channelOverride);
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] Error in DownloadUpdate: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    // =========================================================================
    // ENTRY POINT 7: METHOD EXECUTE - Native Dark-Mode Settings GUI
    // =========================================================================
    public bool OpenSettingsGui()
    {
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            // Trigger initial migration from v2.5.1 if settings.json does not exist yet
            GetLoadedSettings();

            lock (UiLock)
            {
                if (ActiveSettingsWindow != null)
                {
                    try
                    {
                        ActiveSettingsWindow.Dispatcher.Invoke((Action)delegate
                        {
                            if (ActiveSettingsWindow.WindowState == WindowState.Minimized)
                                ActiveSettingsWindow.WindowState = WindowState.Normal;
                            ActiveSettingsWindow.Activate();
                            ActiveSettingsWindow.Topmost = true;
                            ActiveSettingsWindow.Topmost = false;
                        });
                        return true;
                    }
                    catch
                    {
                        ActiveSettingsWindow = null;
                    }
                }
            }

            var uiThread = new Thread(RunSettingsGuiThread);
            uiThread.SetApartmentState(ApartmentState.STA);
            uiThread.IsBackground = true;
            uiThread.Start();
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] Error opening Settings GUI: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    // =========================================================================
    // COMMAND HANDLERS & UPDATE SYSTEM
    // =========================================================================
    private bool IsTwitchCommandSource()
    {
        string source = GetArgString("commandSource").ToLowerInvariant();
        return source == "twitch" || source == "twitchwhisper" || source == "whisper";
    }

    private bool HasVerifiedChatCommandContext()
    {
        string source = GetArgString("commandSource");
        string userId = GetArgString("userId");
        return !string.IsNullOrEmpty(source) && !string.IsNullOrEmpty(userId);
    }

    private bool IsDirectManualEditorTest()
    {
        string userId = GetArgString("userId");
        string userName = GetArgString("user");
        if (string.IsNullOrEmpty(userName))
            userName = GetArgString("userName");
        if (!string.IsNullOrEmpty(userId) || !string.IsNullOrEmpty(userName))
            return false;

        // Reject non-manual sources (Timer, WebSocket/HTTP DoAction, Stream Deck, Chat, etc.)
        if (!string.IsNullOrEmpty(GetArgString("commandSource")))
            return false;
        if (!string.IsNullOrEmpty(GetArgString("eventSource")))
            return false;

        string triggerName = GetArgString("triggerName");
        string triggerCategory = GetArgString("triggerCategory");
        if (!string.IsNullOrEmpty(triggerName))
            return string.Equals(triggerName, "Test", StringComparison.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(triggerCategory))
            return string.Equals(triggerCategory, "Core", StringComparison.OrdinalIgnoreCase);

        // Fallback for unit-test harnesses where trigger metadata is absent and no remote args exist
        return string.IsNullOrEmpty(GetArgString("rawInput")) && string.IsNullOrEmpty(GetArgString("command"));
    }

    private bool IsCurrentUserBroadcaster()
    {
        // Shared Chat safety (Streamer.bot v1.0+): never treat a guest channel's broadcaster as our broadcaster
        if (IsArgTrue("isFromSharedChatGuest"))
            return false;

        string userId = GetArgString("userId");
        string userLogin = GetArgString("userName");
        string userDisplay = GetArgString("user");
        string effectiveLogin = !string.IsNullOrEmpty(userLogin) ? userLogin : userDisplay;

        string bcId = GetArgString("broadcastUserId");
        string bcLogin = GetArgString("broadcastUserName");
        string bcDisplay = GetArgString("broadcastUser");

        // 1. Primary: Strict ID comparison (platform-independent, unspoofable by display name)
        if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(bcId))
            return string.Equals(userId, bcId, StringComparison.OrdinalIgnoreCase);

        // 2. Twitch API broadcaster check (ID-first, login fallback only on Twitch)
        if (IsTwitchCommandSource() && IsConnectedTwitchBroadcaster(userId, effectiveLogin, userDisplay))
            return true;

        // 3. Name-based fallback ONLY for Twitch (YouTube display names are NOT unique!)
        if (IsTwitchCommandSource())
        {
            if (!string.IsNullOrEmpty(effectiveLogin) && !string.IsNullOrEmpty(bcLogin))
                return string.Equals(effectiveLogin, bcLogin, StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(userDisplay) && !string.IsNullOrEmpty(bcDisplay))
                return string.Equals(userDisplay, bcDisplay, StringComparison.OrdinalIgnoreCase);
        }

        // 4. Role/flag fallback ONLY when a verified chat command context is present
        if (HasVerifiedChatCommandContext())
        {
            string role = GetArgString("role");
            if (role == "4" || string.Equals(role, "broadcaster", StringComparison.OrdinalIgnoreCase))
                return true;

            if (IsArgTrue("isBroadcaster") || IsArgTrue("isOwner") || IsArgTrue("isChannelOwner") || IsArgTrue("isTwitchBroadcaster"))
                return true;
        }

        return false;
    }

    protected virtual bool IsConnectedTwitchBroadcaster(string userId, string userLogin, string userDisplay)
    {
        try
        {
            if (!IsTwitchCommandSource())
                return false;

            var bc = CPH.TwitchGetBroadcaster();
            if (bc == null)
                return false;

            if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(bc.UserId))
                return string.Equals(userId, bc.UserId, StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(userLogin) && !string.IsNullOrEmpty(bc.UserLogin))
                return string.Equals(userLogin, bc.UserLogin, StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(userDisplay) && !string.IsNullOrEmpty(bc.UserName))
                return string.Equals(userDisplay, bc.UserName, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] TwitchGetBroadcaster fallback failed: {SanitizeLogText(ex.Message)}");
        }

        return false;
    }

    private bool IsCurrentUserMod()
    {
        if (IsArgTrue("isFromSharedChatGuest") || !HasVerifiedChatCommandContext())
            return false;

        if (IsArgTrue("isMod") || IsArgTrue("isModerator"))
            return true;

        string role = GetArgString("role");
        return role == "3" ||
               string.Equals(role, "moderator", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(role, "mod", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsCurrentUserVip()
    {
        if (IsArgTrue("isFromSharedChatGuest"))
            return false;

        if (IsArgTrue("isVip"))
            return true;

        string role = GetArgString("role");
        return role == "2" || string.Equals(role, "vip", StringComparison.OrdinalIgnoreCase);
    }

    private bool HasAdminPermission(out string userName)
    {
        userName = GetArgString("user");
        if (string.IsNullOrEmpty(userName))
            userName = GetArgString("userName");
        return IsCurrentUserBroadcaster() || IsCurrentUserMod() || IsDirectManualEditorTest();
    }

    private void HandleSetupCommand(string usedCommand, string lang)
    {
        if (!HasAdminPermission(out string userName))
        {
            string msgSetupDenied = Msg("heistMsgSetupDenied", lang);
            SafeSendMessage(
                msgSetupDenied
                    .Replace("%user%", SanitizeUserName(userName))
                    .Replace("%command%", usedCommand));
            return;
        }

        RunFullSetup(usedCommand, lang);
    }

    private bool HasBroadcasterPermission(out string userName)
    {
        userName = GetArgString("user");
        if (string.IsNullOrEmpty(userName))
            userName = GetArgString("userName");
        return IsCurrentUserBroadcaster() || IsDirectManualEditorTest();
    }

    private void HandleUpdateCommand(string usedCommand, string lang)
    {
        if (!HasBroadcasterPermission(out string userName))
        {
            string msgDenied = Msg("heistMsgUpdateDenied", lang);
            SafeSendMessage(
                msgDenied
                    .Replace("%user%", SanitizeUserName(userName))
                    .Replace("%command%", usedCommand));
            return;
        }

        if (IsManualUpdateRateLimited())
        {
            CPH.LogInfo("[Bankheist] Manual update check throttled (cooldown active).");
            return;
        }

        CPH.SetGlobalVar(VarLastManualUpdateIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture), true);
        RunUpdateCheck(usedCommand, lang, isManualCommand: true);
    }

    private string NormalizeUpdateChannel(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return DefaultUpdateChannel;

        string s = raw.Trim().ToLowerInvariant();
        if (s == "dev" || s == "beta" || s == "develop" || s == "development" || s == "nightly")
            return "dev";
        if (s == "stable" || s == "release" || s == "releases" || s == "main")
            return "stable";

        return DefaultUpdateChannel;
    }

    private string GetActiveUpdateChannel()
    {
        BankheistSettings settings = GetLoadedSettings();
        return NormalizeUpdateChannel(settings != null ? settings.UpdateChannel : DefaultUpdateChannel);
    }

    private void ParseUpdateDownloadFlags(string rawInput, out bool forceDownload, out bool fullImport, out string channelOverride)
    {
        forceDownload = false;
        fullImport = false;
        channelOverride = "";
        if (string.IsNullOrWhiteSpace(rawInput))
            return;

        string[] parts = rawInput.ToLowerInvariant().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            if (p == "force" || p == "rollback")
                forceDownload = true;
            else if (p == "full" || p == "all" || p == "init" || p == "initial")
                fullImport = true;
            else if (p == "stable" || p == "main" || p == "release")
                channelOverride = "stable";
            else if (p == "dev" || p == "beta")
                channelOverride = "dev";
        }
    }

    private bool IsSafeCommitSha(string sha)
    {
        if (string.IsNullOrWhiteSpace(sha) || sha.Length > 64)
            return false;
        try { return StrictCommitShaRegex.IsMatch(sha); }
        catch { return false; }
    }

    private bool IsSafeUpdateFolderName(string folderName)
    {
        if (string.IsNullOrWhiteSpace(folderName) || folderName.Length > 32)
            return false;
        try { return StrictUpdateFolderRegex.IsMatch(folderName); }
        catch { return false; }
    }

    private UpdateCheckResult CheckUpdateStatusCore(string channelOverride = null)
    {
        string channel = string.IsNullOrWhiteSpace(channelOverride)
            ? GetActiveUpdateChannel()
            : NormalizeUpdateChannel(channelOverride);

        CPH.SetGlobalVar(VarScriptVersion, ScriptVersion, true);
        CPH.SetGlobalVar(VarUpdateChannel, channel, true);
        CPH.SetGlobalVar(VarLastUpdateCheckIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture), true);

        var result = new UpdateCheckResult
        {
            Success = false,
            Channel = channel,
            CurrentVersion = ScriptVersion,
            RemoteVersion = ScriptVersion,
            ReleaseUrl = channel == "dev" ? GitHubDevBranchUrl : GitHubReleasesFallbackUrl
        };

        try
        {
            if (channel == "dev")
            {
                string json = FetchLatestReleaseJson(GitHubDevCommitUrl, UpdateCheckTimeoutMs);
                if (string.IsNullOrEmpty(json))
                {
                    result.Message = "Keine Antwort von GitHub (dev-Branch).";
                    return result;
                }

                JObject obj = JObject.Parse(json);
                string fullSha = obj["sha"] != null ? obj["sha"].ToString().Trim() : "";
                if (!IsSafeCommitSha(fullSha))
                {
                    result.Message = "Ungültige Commit-SHA vom dev-Branch erhalten.";
                    return result;
                }

                string shortSha = fullSha.Substring(0, 7).ToLowerInvariant();
                string htmlUrl = ValidateReleaseUrl(obj["html_url"] != null ? obj["html_url"].ToString().Trim() : "");
                if (htmlUrl == GitHubReleasesFallbackUrl)
                    htmlUrl = GitHubDevBranchUrl;

                string installedSha = !string.IsNullOrEmpty(BuiltDevSha)
                    ? BuiltDevSha.Trim().ToLowerInvariant()
                    : GetGlobalStringRaw(VarInstalledDevSha).Trim().ToLowerInvariant(); installedSha = ResolveInstalledDevShaWithFolderFallback(installedSha);
                if (!string.IsNullOrEmpty(BuiltDevSha))
                    CPH.SetGlobalVar(VarInstalledDevSha, BuiltDevSha.Trim().ToLowerInvariant(), true);

                bool updateAvailable = string.IsNullOrEmpty(installedSha) || !installedSha.StartsWith(shortSha, StringComparison.OrdinalIgnoreCase);

                CPH.SetGlobalVar(VarLatestDevSha, shortSha, true);
                CPH.SetGlobalVar(VarLatestVersion, "dev-" + shortSha, true);
                CPH.SetGlobalVar(VarUpdateAvailable, updateAvailable ? "true" : "false", true);

                result.Success = true;
                result.RemoteVersion = ScriptVersion + " (" + shortSha + ")";
                result.TagOrRef = fullSha; // Pin to exact commit SHA instead of mutable 'dev' branch
                result.FolderName = "dev-" + shortSha;
                result.RemoteSha = shortSha;
                result.UpdateAvailable = updateAvailable;
                result.IsDowngrade = false;
                result.ReleaseUrl = htmlUrl;
                result.Message = updateAvailable
                    ? $"Dev-Update verfügbar: v{ScriptVersion} ({shortSha})"
                    : $"Dev-Branch aktuell (Commit {shortSha})";
                return result;
            }
            else
            {
                string json = FetchLatestReleaseJson(GitHubLatestReleaseUrl, UpdateCheckTimeoutMs);
                if (string.IsNullOrEmpty(json))
                {
                    result.Message = "Keine Antwort von GitHub (Stable Releases).";
                    return result;
                }

                JObject obj = JObject.Parse(json);
                string tagName = obj["tag_name"] != null ? obj["tag_name"].ToString().Trim() : "";
                string releaseUrl = ValidateReleaseUrl(obj["html_url"] != null ? obj["html_url"].ToString().Trim() : "");
                string cleanLatest = NormalizeVersionString(tagName);

                if (!IsSafeTagName(tagName) || !IsSafeCleanVersion(cleanLatest))
                {
                    result.Message = "Ungültiger Release-Tag von GitHub erhalten.";
                    return result;
                }

                bool isCurrentlyDev = ScriptVersion.IndexOf("-dev", StringComparison.OrdinalIgnoreCase) >= 0;
                bool updateAvailable = IsNewerVersion(ScriptVersion, cleanLatest);
                bool isDowngrade = !updateAvailable && (isCurrentlyDev || IsNewerVersion(cleanLatest, ScriptVersion));

                CPH.SetGlobalVar(VarLatestVersion, cleanLatest, true);
                CPH.SetGlobalVar(VarUpdateAvailable, updateAvailable ? "true" : "false", true);

                result.Success = true;
                result.RemoteVersion = cleanLatest;
                result.TagOrRef = tagName;
                result.FolderName = cleanLatest;
                result.UpdateAvailable = updateAvailable;
                result.IsDowngrade = isDowngrade;
                result.ReleaseUrl = releaseUrl;
                result.Message = updateAvailable
                    ? $"Stable-Update verfügbar: v{cleanLatest}"
                    : (isDowngrade
                        ? $"Aktuell auf v{ScriptVersion} (Stable Release: v{cleanLatest} — Rollback möglich)"
                        : $"Aktuell (v{ScriptVersion}, Stable: v{cleanLatest})");
                return result;
            }
        }
        catch (Exception ex)
        {
            result.Message = "Update-Prüfung fehlgeschlagen: " + SanitizeLogText(ex.Message);
            return result;
        }
    }

    private UpdateDownloadResult DownloadUpdatePackageCore(string channelOverride, bool forceDownload, bool fullImport, bool allowDowngrade)
    {
        var dlResult = new UpdateDownloadResult
        {
            Success = false,
            Channel = string.IsNullOrWhiteSpace(channelOverride) ? GetActiveUpdateChannel() : NormalizeUpdateChannel(channelOverride),
            TargetVersion = ScriptVersion
        };

        UpdateCheckResult check = CheckUpdateStatusCore(dlResult.Channel);
        if (!check.Success)
        {
            dlResult.Message = check.Message;
            return dlResult;
        }

        dlResult.TargetVersion = check.RemoteVersion;
        dlResult.ReleaseUrl = check.ReleaseUrl;

        bool canProceed = check.UpdateAvailable || forceDownload || (allowDowngrade && check.IsDowngrade);
        if (!canProceed)
        {
            dlResult.UpToDate = true;
            dlResult.Message = check.Message;
            return dlResult;
        }

        if (!IsSafeUpdateFolderName(check.FolderName))
        {
            dlResult.Message = "Ungültiger Zielordnername.";
            return dlResult;
        }

        string targetFileKind = fullImport ? "import" : "update";
        string rawUrl = string.Format(CultureInfo.InvariantCulture, GitHubRawFileUrlTemplate, Uri.EscapeDataString(check.TagOrRef), targetFileKind + ".sb");
        string importContent = DownloadImportString(rawUrl, UpdateDownloadTimeoutMs);

        if (string.IsNullOrEmpty(importContent) && !fullImport)
        {
            CPH.LogInfo($"[Bankheist] No update.sb found for {SanitizeLogText(check.TagOrRef)}, falling back to full import.sb.");
            targetFileKind = "import";
            rawUrl = string.Format(CultureInfo.InvariantCulture, GitHubRawFileUrlTemplate, Uri.EscapeDataString(check.TagOrRef), "import.sb");
            importContent = DownloadImportString(rawUrl, UpdateDownloadTimeoutMs);
        }

        if (string.IsNullOrEmpty(importContent))
        {
            CPH.LogError($"[Bankheist] Failed to download {targetFileKind}.sb from {SanitizeLogText(rawUrl)}");
            dlResult.Message = $"Download von {targetFileKind}.sb fehlgeschlagen.";
            return dlResult;
        }

        importContent = importContent.Trim();
        if (!ValidateStreamerBotImportPayload(importContent, out string validationError))
        {
            CPH.LogError($"[Bankheist] Downloaded {targetFileKind}.sb failed integrity check: {SanitizeLogText(validationError)}");
            dlResult.Message = "Integritätsprüfung fehlgeschlagen: " + validationError;
            return dlResult;
        }

        string fileName = targetFileKind == "update" ? "update.sb" : "import.sb";
        if (RequireSha256Verification)
        {
            string sumsUrl = string.Format(CultureInfo.InvariantCulture, GitHubRawFileUrlTemplate, Uri.EscapeDataString(check.TagOrRef), Sha256SumsFileName);
            string sumsContent = HttpGetBounded(sumsUrl, "raw.githubusercontent.com", "text/plain", UpdateCheckTimeoutMs, MaxSha256SumsBytes);
            if (!VerifyPayloadSha256(importContent, fileName, sumsContent, out string shaError))
            {
                CPH.LogError($"[Bankheist] SHA-256 verification failed for {fileName} ({SanitizeLogText(check.TagOrRef)}): {SanitizeLogText(shaError)}");
                dlResult.Message = "SHA-256-Prüfung fehlgeschlagen: " + shaError;
                return dlResult;
            }
        }

        EnsurePluginDirectoryAndReadmeLink();

        string updatesBaseDir = Path.GetFullPath(GetUpdateOutputDirectory());
        string versionDir = Path.GetFullPath(GetUpdateVersionDirectory(check.FolderName));
        string updatesBasePrefix = updatesBaseDir.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? updatesBaseDir
            : updatesBaseDir + Path.DirectorySeparatorChar;
        if (!versionDir.StartsWith(updatesBasePrefix, StringComparison.OrdinalIgnoreCase))
        {
            CPH.LogError("[Bankheist] Update download aborted: resolved version directory escaped updates directory.");
            dlResult.Message = "Ungültiger Zielpfad (Path Traversal verhindert).";
            return dlResult;
        }

        Directory.CreateDirectory(versionDir);
        string filePath = Path.GetFullPath(Path.Combine(versionDir, fileName));

        string expectedPrefix = versionDir.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? versionDir
            : versionDir + Path.DirectorySeparatorChar;
        if (!filePath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            CPH.LogError("[Bankheist] Update download aborted: resolved path escaped version directory.");
            dlResult.Message = "Ungültiger Dateipfad (Path Traversal verhindert).";
            return dlResult;
        }

        File.WriteAllText(filePath, importContent, Encoding.ASCII);

        if (check.Channel == "dev" && !string.IsNullOrEmpty(check.RemoteSha))
        {
            CPH.SetGlobalVar(VarLastDownloadedDevSha, check.RemoteSha, true);
            if (string.IsNullOrEmpty(BuiltDevSha))
                CPH.SetGlobalVar(VarInstalledDevSha, check.RemoteSha, true);
        }

        bool copiedToClipboard = TryCopyToClipboard(importContent);
        CPH.LogInfo($"[Bankheist] Downloaded {check.RemoteVersion} ({check.Channel}) {targetFileKind}.sb to '{SanitizeLogText(filePath)}' (clipboard: {copiedToClipboard}).");

        dlResult.Success = true;
        dlResult.CopiedToClipboard = copiedToClipboard;
        dlResult.FileKind = targetFileKind;
        dlResult.FilePath = filePath;
        dlResult.Message = copiedToClipboard
            ? $"{fileName} ({check.RemoteVersion}) gespeichert & in die Zwischenablage kopiert! In Streamer.bot: Import → Strg+V → Overwrite Existing."
            : $"{fileName} ({check.RemoteVersion}) gespeichert unter: {filePath}";
        return dlResult;
    }

    private bool VerifyPayloadSha256(string payloadText, string expectedFileName, string sha256SumsContent, out string error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(sha256SumsContent))
        {
            error = "SHA256SUMS fehlt oder konnte nicht geladen werden.";
            return false;
        }

        string expectedHash = null;
        string[] lines = sha256SumsContent.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                continue;

            int sep = line.IndexOfAny(new char[] { ' ', '\t' });
            if (sep <= 0)
                continue;

            string hashPart = line.Substring(0, sep).Trim().ToLowerInvariant();
            string namePart = line.Substring(sep).Trim().TrimStart('*');
            if (string.Equals(Path.GetFileName(namePart), expectedFileName, StringComparison.OrdinalIgnoreCase) &&
                hashPart.Length == 64)
            {
                expectedHash = hashPart;
                break;
            }
        }

        if (string.IsNullOrEmpty(expectedHash))
        {
            error = "Kein SHA-256-Eintrag für '" + expectedFileName + "' in SHA256SUMS gefunden.";
            return false;
        }

        using (var sha = SHA256.Create())
        {
            Func<string, string> computeHex = delegate (string txt)
            {
                byte[] h = sha.ComputeHash(new UTF8Encoding(false).GetBytes(txt ?? ""));
                var hex = new StringBuilder(64);
                for (int i = 0; i < h.Length; i++)
                    hex.Append(h[i].ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            };
            string rawPayload = payloadText ?? "";
            string actualHash = computeHex(rawPayload);
            bool matched = string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase);
            if (!matched && !rawPayload.EndsWith("\n", StringComparison.Ordinal))
                matched = string.Equals(computeHex(rawPayload + "\n"), expectedHash, StringComparison.OrdinalIgnoreCase);
            if (!matched)
            {
                string trimmedPayload = rawPayload.Trim();
                if (trimmedPayload.Length != rawPayload.Length)
                    matched = string.Equals(computeHex(trimmedPayload), expectedHash, StringComparison.OrdinalIgnoreCase);
            }

            if (!matched)
            {
                error = "Hash-Abweichung für '" + expectedFileName + "' (erwartet: " + expectedHash.Substring(0, 12) + "..., erhalten: " + actualHash.Substring(0, 12) + "...).";
                return false;
            }
        }
        return true;
    }

    private void HandleGetUpdateCommand(string usedCommand, string lang, bool forceDownload, bool fullImport = false, string channelOverride = "")
    {
        if (!HasBroadcasterPermission(out string userName))
        {
            string msgDenied = Msg("heistMsgUpdateDownloadDenied", lang);
            SafeSendMessage(
                msgDenied
                    .Replace("%user%", SanitizeUserName(userName))
                    .Replace("%command%", usedCommand));
            return;
        }

        if (IsManualUpdateRateLimited())
        {
            CPH.LogInfo("[Bankheist] Manual update download throttled (cooldown active).");
            return;
        }
        CPH.SetGlobalVar(VarLastManualUpdateIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture), true);

        string effectiveChannel = string.IsNullOrWhiteSpace(channelOverride)
            ? GetActiveUpdateChannel()
            : NormalizeUpdateChannel(channelOverride);

        // If user explicitly requests 'stable' while running a dev build, allow rollback/downgrade automatically
        bool allowDowngrade = forceDownload ||
            (string.Equals(channelOverride, "stable", StringComparison.OrdinalIgnoreCase) &&
             ScriptVersion.IndexOf("-dev", StringComparison.OrdinalIgnoreCase) >= 0);

        // Persist channel switch if explicitly specified in command
        if (!string.IsNullOrWhiteSpace(channelOverride))
        {
            BankheistSettings current = GetLoadedSettings().Clone();
            if (!string.Equals(current.UpdateChannel, effectiveChannel, StringComparison.OrdinalIgnoreCase))
            {
                current.UpdateChannel = effectiveChannel;
                SaveSettingsWithBackup(current, false);
            }
        }

        UpdateDownloadResult dl = DownloadUpdatePackageCore(effectiveChannel, forceDownload, fullImport, allowDowngrade);
        if (dl.UpToDate)
        {
            string msgUpToDate = Msg("heistMsgUpdateUpToDate", lang);
            SafeSendMessage(
                msgUpToDate
                    .Replace("%currentVersion%", ScriptVersion)
                    .Replace("%latestVersion%", dl.TargetVersion)
                    .Replace("%url%", dl.ReleaseUrl ?? GitHubReleasesFallbackUrl)
                    .Replace("%command%", usedCommand));
            return;
        }

        if (!dl.Success)
        {
            string msgFailed = Msg("heistMsgUpdateDownloadFailed", lang);
            SafeSendMessage(
                msgFailed
                    .Replace("%latestVersion%", dl.TargetVersion ?? ScriptVersion)
                    .Replace("%currentVersion%", ScriptVersion)
                    .Replace("%command%", usedCommand));
            return;
        }

        string templateKey = dl.CopiedToClipboard ? "heistMsgUpdateDownloadSuccess" : "heistMsgUpdateDownloadFileOnly";
        string msgResult = Msg(templateKey, lang);
        SafeSendMessage(
            msgResult
                .Replace("%latestVersion%", dl.TargetVersion)
                .Replace("%currentVersion%", ScriptVersion)
                .Replace("%filePath%", FormatChatSafePath(dl.FilePath, false))
                .Replace("%url%", dl.ReleaseUrl ?? GitHubReleasesFallbackUrl)
                .Replace("%command%", usedCommand));
    }

    private void TryRunScheduledUpdateCheck(string usedCommand, string lang)
    {
        try
        {
            if (!IsConfigBoolTrue("heistCheckForUpdates", true))
                return;

            string rawLastCheck = GetGlobalStringRaw(VarLastUpdateCheckIso);
            if (TryParseIsoUtc(rawLastCheck, out DateTime lastCheckUtc))
            {
                if ((GetUtcNow() - lastCheckUtc).TotalHours < UpdateCheckIntervalHours)
                    return;
            }

            RunUpdateCheck(usedCommand, lang, isManualCommand: false);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Scheduled update check skipped: {SanitizeLogText(ex.Message)}");
        }
    }

    private void RunUpdateCheck(string usedCommand, string lang, bool isManualCommand)
    {
        UpdateCheckResult check = CheckUpdateStatusCore();
        if (!check.Success)
        {
            CPH.LogWarn($"[Bankheist] Update check failed ({check.Channel}): {SanitizeLogText(check.Message)}");
            if (isManualCommand)
            {
                string msgFailed = Msg("heistMsgUpdateCheckFailed", lang);
                SafeSendMessage(
                    msgFailed
                        .Replace("%currentVersion%", ScriptVersion)
                        .Replace("%command%", usedCommand));
            }
            return;
        }

        if (check.UpdateAvailable)
        {
            CPH.LogWarn($"[Bankheist] Update available ({check.Channel})! Current: v{ScriptVersion} -> Latest: {check.RemoteVersion} | {check.ReleaseUrl}");

            bool notifyChat = isManualCommand || IsConfigBoolTrue("heistUpdateNotifyChat", true);
            if (notifyChat)
            {
                string msgUpdate = Msg("heistMsgUpdateAvailable", lang);
                SafeSendMessage(
                    msgUpdate
                        .Replace("%currentVersion%", ScriptVersion)
                        .Replace("%latestVersion%", check.RemoteVersion)
                        .Replace("%url%", check.ReleaseUrl)
                        .Replace("%command%", usedCommand));
            }
        }
        else
        {
            CPH.LogInfo($"[Bankheist] Up to date ({check.Channel}, v{ScriptVersion}, remote: {check.RemoteVersion}).");
            if (isManualCommand)
            {
                string msgUpToDate = Msg("heistMsgUpdateUpToDate", lang);
                SafeSendMessage(
                    msgUpToDate
                        .Replace("%currentVersion%", ScriptVersion)
                        .Replace("%latestVersion%", check.RemoteVersion)
                        .Replace("%url%", check.ReleaseUrl)
                        .Replace("%command%", usedCommand));
            }
        }
    }

    // -------------------------------------------------------------------------
    // PROTECTED VIRTUAL HOOKS (for deterministic C# unit tests)
    // -------------------------------------------------------------------------
    protected virtual DateTime GetUtcNow()
    {
        return DateTime.UtcNow;
    }

    protected virtual string FetchLatestReleaseJson(string apiUrl, int timeoutMs)
    {
        return HttpGetBounded(apiUrl, "api.github.com", "application/vnd.github+json", timeoutMs, MaxReleaseJsonBytes);
    }

    protected virtual string DownloadImportString(string rawUrl, int timeoutMs)
    {
        return HttpGetBounded(rawUrl, "raw.githubusercontent.com", "text/plain", timeoutMs, MaxImportDownloadBytes);
    }

    protected virtual string GetPluginRootDirectory()
    {
        return Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, PluginsRootFolderName), GitHubRepoName);
    }

    protected virtual string GetUpdateOutputDirectory()
    {
        return Path.Combine(GetPluginRootDirectory(), PluginUpdatesFolderName);
    }

    protected virtual string GetUpdateVersionDirectory(string folderName)
    {
        // Flat standard path: plugins\sbot_bankheist\updates\<ver|dev-sha>\
        return Path.Combine(GetUpdateOutputDirectory(), folderName);
    }

    protected virtual string GetDataDirectory()
    {
        return Path.Combine(GetPluginRootDirectory(), PluginDataFolderName);
    }

    protected virtual string GetSettingsFilePath()
    {
        return Path.Combine(GetDataDirectory(), PluginSettingsFileName);
    }

    protected virtual string GetBackupsDirectory()
    {
        return Path.Combine(GetDataDirectory(), PluginBackupsFolderName);
    }

    protected virtual string GetStreamElementsJwtFilePath()
    {
        return Path.Combine(GetDataDirectory(), StreamElementsJwtFileName);
    }

    protected virtual string GetAudioAssetsDirectory()
    {
        return Path.Combine(Path.Combine(GetDataDirectory(), PluginAssetsFolderName), PluginAudioFolderName);
    }

    private string ResolveAudioFilePath(string rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
            return "";

        string trimmed = rawPath.Trim().Trim('"');
        if (Path.IsPathRooted(trimmed))
            return trimmed;

        string normalizedRel = trimmed.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        if (normalizedRel.StartsWith("." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            normalizedRel = normalizedRel.Substring(2);

        string inPluginRoot = Path.Combine(GetPluginRootDirectory(), normalizedRel);
        if (File.Exists(inPluginRoot))
            return inPluginRoot;

        string fileOnly = Path.GetFileName(normalizedRel);
        if (!string.IsNullOrWhiteSpace(fileOnly))
        {
            string inAudioDir = Path.Combine(GetAudioAssetsDirectory(), fileOnly);
            if (File.Exists(inAudioDir))
                return inAudioDir;
            return inAudioDir;
        }

        return inPluginRoot;
    }

    private string NormalizeAudioSettingPath(string rawPath, string canonicalFileName)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
            return "";

        string trimmed = rawPath.Trim().Trim('"');
        try
        {
            string audioDir = GetAudioAssetsDirectory();
            if (Path.IsPathRooted(trimmed))
            {
                string srcFull = Path.GetFullPath(trimmed);
                string audioDirFull = Path.GetFullPath(audioDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (srcFull.StartsWith(audioDirFull, StringComparison.OrdinalIgnoreCase))
                    return RelativeAudioPrefix + Path.GetFileName(srcFull);

                string ext = Path.GetExtension(srcFull);
                string targetName = !string.IsNullOrWhiteSpace(canonicalFileName)
                    ? (Path.GetFileNameWithoutExtension(canonicalFileName) + (string.IsNullOrEmpty(ext) ? ".mp3" : ext.ToLowerInvariant()))
                    : Path.GetFileName(srcFull);
                if (File.Exists(srcFull))
                {
                    Directory.CreateDirectory(audioDir);
                    File.Copy(srcFull, Path.Combine(audioDir, targetName), true);
                }
                return RelativeAudioPrefix + targetName;
            }
        }
        catch { }

        string fileName = Path.GetFileName(trimmed.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar));
        return string.IsNullOrWhiteSpace(fileName) ? "" : (RelativeAudioPrefix + fileName);
    }

    private void EnsurePluginDirectoryAndReadmeLink()
    {
        try
        {
            string pluginRoot = Path.GetFullPath(GetPluginRootDirectory());
            Directory.CreateDirectory(pluginRoot);
            Directory.CreateDirectory(GetAudioAssetsDirectory());

            string lnkPath = Path.Combine(pluginRoot, PluginReadmeLinkFileName);
            if (File.Exists(lnkPath))
                return;

            if (TryCreatePluginReadmeShortcut(pluginRoot, GitHubRepoUrl))
                return;

            string urlFallbackPath = Path.Combine(pluginRoot, PluginReadmeUrlFallbackFileName);
            if (!File.Exists(urlFallbackPath))
            {
                string content = "[InternetShortcut]\r\nURL=" + GitHubRepoUrl + "\r\n";
                File.WriteAllText(urlFallbackPath, content, new UTF8Encoding(false));
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Could not create plugin readme link: {SanitizeLogText(ex.Message)}");
        }
    }

    protected virtual bool TryCreatePluginReadmeShortcut(string pluginRoot, string repoUrl)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(pluginRoot) || string.IsNullOrWhiteSpace(repoUrl))
                return false;
            if (!repoUrl.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
                return false;

            string lnkPath = Path.Combine(pluginRoot, PluginReadmeLinkFileName);
            string windowsDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (string.IsNullOrEmpty(windowsDir))
                return false;

            // Use WScript.Shell via COM reflection (no powershell.exe process spawn / no AV/EDR false positives)
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
                return false;

            object shell = Activator.CreateInstance(shellType);
            if (shell == null)
                return false;

            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            if (shortcut == null)
                return false;

            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { Path.Combine(windowsDir, "explorer.exe") });
            scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { repoUrl });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { repoUrl });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);

            return File.Exists(lnkPath);
        }
        catch
        {
            return false;
        }
    }

    protected virtual string GetOptionalGitHubToken()
    {
        // Export-safe private repo support: read optional Fine-Grained PAT ONLY from local file (DPAPI or plaintext) or env var,
        // never from Streamer.bot arguments or global variables.
        string fileToken = ReadSecretFile(GitHubTokenFileName);
        if (!string.IsNullOrEmpty(fileToken))
            return fileToken;

        try
        {
            string envToken = Environment.GetEnvironmentVariable(GitHubTokenEnvVar);
            string cleaned = StripControlChars(envToken).Trim();
            if (!string.IsNullOrEmpty(cleaned))
                return cleaned;
        }
        catch
        {
            // Ignore environment variable read errors
        }

        return "";
    }

    protected virtual bool TryCopyToClipboard(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        try
        {
            string systemDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string clipPath = !string.IsNullOrEmpty(systemDir) ? Path.Combine(systemDir, "clip.exe") : "clip.exe";
            if (!File.Exists(clipPath))
                return false;

            var startInfo = new ProcessStartInfo
            {
                FileName = clipPath,
                UseShellExecute = false,
                RedirectStandardInput = true,
                CreateNoWindow = true
            };

            using (var process = Process.Start(startInfo))
            {
                if (process == null)
                    return false;

                using (StreamWriter writer = process.StandardInput)
                {
                    writer.Write(text);
                }

                if (!process.WaitForExit(3000))
                {
                    try { process.Kill(); } catch { }
                    return false;
                }

                return process.ExitCode == 0;
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Could not copy import string to clipboard: {SanitizeLogText(ex.Message)}");
            return false;
        }
    }

    // -------------------------------------------------------------------------
    // SECURITY & VALIDATION HELPERS
    // -------------------------------------------------------------------------
    private string HttpGetBounded(string url, string expectedHost, string acceptHeader, int timeoutMs, int maxBytes)
    {
        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri currentUri) ||
                !string.Equals(currentUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(currentUri.Host, expectedHost, StringComparison.OrdinalIgnoreCase))
            {
                CPH.LogError($"[Bankheist] Blocked unexpected URL/host: '{SanitizeLogText(url)}'");
                return null;
            }

            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch
            {
                // Ignore if OS/runtime restricts manual TLS configuration
            }

            const int maxRedirects = 3;
            for (int hop = 0; hop <= maxRedirects; hop++)
            {
                var request = (HttpWebRequest)WebRequest.Create(currentUri);
                request.Method = "GET";
                request.AllowAutoRedirect = false; // Validate redirect targets BEFORE sending any request/headers
                if (!string.IsNullOrEmpty(acceptHeader))
                    request.Accept = acceptHeader;
                request.UserAgent = "Streamer.bot-" + GitHubRepoName + "/" + ScriptVersion;
                request.Timeout = timeoutMs;
                request.ReadWriteTimeout = timeoutMs;

                // Attach optional private-repo Bearer token ONLY on the initial trusted GitHub host (never leak on redirects)
                if (hop == 0 &&
                    (string.Equals(currentUri.Host, "api.github.com", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(currentUri.Host, "raw.githubusercontent.com", StringComparison.OrdinalIgnoreCase)))
                {
                    string token = GetOptionalGitHubToken();
                    if (!string.IsNullOrEmpty(token))
                        request.Headers["Authorization"] = "Bearer " + token;
                }

                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    int statusCode = (int)response.StatusCode;
                    if (statusCode == 301 || statusCode == 302 || statusCode == 303 || statusCode == 307 || statusCode == 308)
                    {
                        if (hop >= maxRedirects)
                        {
                            CPH.LogError("[Bankheist] Blocked HTTP request: too many redirects.");
                            return null;
                        }

                        string location = response.Headers["Location"];
                        if (string.IsNullOrWhiteSpace(location) || !Uri.TryCreate(currentUri, location, out Uri nextUri))
                        {
                            CPH.LogError("[Bankheist] Blocked invalid HTTP redirect Location header.");
                            return null;
                        }

                        if (!string.Equals(nextUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                            (!string.Equals(nextUri.Host, expectedHost, StringComparison.OrdinalIgnoreCase) &&
                             !nextUri.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase)))
                        {
                            CPH.LogError($"[Bankheist] Blocked unexpected HTTP redirect target: '{SanitizeLogText(nextUri.Host)}'.");
                            return null;
                        }

                        currentUri = nextUri;
                        continue;
                    }

                    using (var responseStream = response.GetResponseStream())
                    {
                        return responseStream == null ? "" : ReadStreamBoundedUtf8(responseStream, maxBytes);
                    }
                }
            }
            return null;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] HTTP GET failed for '{expectedHost}': {SanitizeLogText(ex.Message)}");
            LogGitHubTokenHint(ex);
            return null;
        }
    }

    private void LogGitHubTokenHint(Exception ex)
    {
        try
        {
            var webEx = ex as WebException;
            var httpResp = webEx != null ? webEx.Response as HttpWebResponse : null;
            if (httpResp == null) return;

            int code = (int)httpResp.StatusCode;
            if (code != 404 && code != 401 && code != 403) return;

            string tokenPath = Path.Combine(GetDataDirectory(), GitHubTokenFileName);
            if (string.IsNullOrEmpty(GetOptionalGitHubToken()))
            {
                CPH.LogWarn($"[Bankheist] HINT: HTTP {code} from GitHub. If the repository '{GitHubRepoOwner}/{GitHubRepoName}' is PRIVATE, a GitHub token is required. " +
                    $"Create the file '{SanitizeLogText(tokenPath)}' (1 line: Fine-Grained PAT with 'Contents: Read-only' for this repo) " +
                    $"or set the environment variable '{GitHubTokenEnvVar}' and restart Streamer.bot.");
            }
            else
            {
                CPH.LogWarn($"[Bankheist] HINT: HTTP {code} from GitHub although a token was found. Check that the token is valid, not expired, and has 'Contents: Read-only' access to '{GitHubRepoOwner}/{GitHubRepoName}'.");
            }
        }
        catch { }
    }

    private string ReadStreamBoundedUtf8(Stream stream, int maxBytes)
    {
        using (var ms = new MemoryStream())
        {
            byte[] buffer = new byte[8192];
            int totalRead = 0;
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                totalRead += read;
                if (totalRead > maxBytes)
                    throw new InvalidOperationException("HTTP response exceeded maximum allowed size.");
                ms.Write(buffer, 0, read);
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }
    }

    private bool ValidateStreamerBotImportPayload(string importContent, out string error)
    {
        error = null;
        if (string.IsNullOrEmpty(importContent) || !importContent.StartsWith("U0JBRR", StringComparison.Ordinal))
        {
            error = "Missing Streamer.bot SBAE header.";
            return false;
        }

        if (importContent.Length > MaxImportDownloadBytes)
        {
            error = "Import string exceeds maximum allowed length.";
            return false;
        }

        try
        {
            byte[] rawBytes = Convert.FromBase64String(importContent);
            if (rawBytes.Length < 14 ||
                rawBytes[0] != (byte)'S' || rawBytes[1] != (byte)'B' ||
                rawBytes[2] != (byte)'A' || rawBytes[3] != (byte)'E' ||
                rawBytes[4] != 0x1F || rawBytes[5] != 0x8B)
            {
                error = "Invalid SBAE/GZip binary header.";
                return false;
            }

            string jsonText;
            using (var inputMs = new MemoryStream(rawBytes, 4, rawBytes.Length - 4))
            using (var gzip = new GZipStream(inputMs, CompressionMode.Decompress))
            {
                jsonText = ReadStreamBoundedUtf8(gzip, MaxImportDecompressedBytes);
            }

            JObject parsed = JObject.Parse(jsonText);
            if (parsed["version"] == null || parsed["meta"] == null || parsed["data"] == null)
            {
                error = "Decompressed JSON missing required 'version', 'meta', or 'data' fields.";
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private string ValidateReleaseUrl(string rawUrl)
    {
        if (!string.IsNullOrEmpty(rawUrl) &&
            rawUrl.IndexOf("..", StringComparison.Ordinal) < 0 &&
            Uri.TryCreate(rawUrl, UriKind.Absolute, out Uri uri) &&
            string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
            uri.AbsoluteUri.StartsWith(GitHubReleaseUrlPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return uri.AbsoluteUri;
        }
        return GitHubReleasesFallbackUrl;
    }

    private bool IsSafeTagName(string tagName)
    {
        return !string.IsNullOrEmpty(tagName) && tagName.Length <= 32 && StrictTagNameRegex.IsMatch(tagName);
    }

    private bool IsSafeCleanVersion(string cleanVersion)
    {
        return !string.IsNullOrEmpty(cleanVersion) && cleanVersion.Length <= 24 && StrictCleanVersionRegex.IsMatch(cleanVersion);
    }

    private bool IsManualUpdateRateLimited()
    {
        string raw = GetGlobalStringRaw(VarLastManualUpdateIso);
        if (TryParseIsoUtc(raw, out DateTime lastUtc))
        {
            double delta = (GetUtcNow() - lastUtc).TotalSeconds;
            return delta >= 0 && delta < ManualUpdateCooldownSeconds;
        }
        return false;
    }

    private string FormatChatSafePath(string fullPath, bool isDirectory)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
            return isDirectory ? ".\\" : "";

        try
        {
            string normalizedTarget = Path.GetFullPath(fullPath).TrimEnd('\\', '/');
            string baseDirRaw = AppDomain.CurrentDomain.BaseDirectory;
            if (!string.IsNullOrWhiteSpace(baseDirRaw))
            {
                string baseDir = Path.GetFullPath(baseDirRaw).TrimEnd('\\', '/');
                string basePrefix = baseDir + Path.DirectorySeparatorChar;
                if (normalizedTarget.StartsWith(basePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    string rel = normalizedTarget.Substring(basePrefix.Length).Replace('/', '\\').Trim('\\');
                    string baseFolderName = Path.GetFileName(baseDir);
                    string combined = !string.IsNullOrEmpty(baseFolderName) ? ".\\" + baseFolderName + "\\" + rel : ".\\" + rel;
                    return isDirectory ? combined + "\\" : combined;
                }
            }

            if (isDirectory)
            {
                string leaf = Path.GetFileName(normalizedTarget);
                return !string.IsNullOrEmpty(leaf) ? ".\\" + leaf + "\\" : ".\\";
            }

            string fileName = Path.GetFileName(normalizedTarget);
            string parentDir = Path.GetDirectoryName(normalizedTarget);
            string parentName = !string.IsNullOrEmpty(parentDir) ? Path.GetFileName(parentDir.TrimEnd('\\', '/')) : "";
            return !string.IsNullOrEmpty(parentName) && !string.IsNullOrEmpty(fileName)
                ? ".\\" + parentName + "\\" + fileName
                : (!string.IsNullOrEmpty(fileName) ? ".\\" + fileName : ".\\");
        }
        catch
        {
            return isDirectory ? ".\\" + PluginsRootFolderName + "\\" + GitHubRepoName + "\\" : "update.sb";
        }
    }

    private string NormalizeVersionString(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return "";

        string s = raw.Trim();
        if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            s = s.Substring(1);

        int suffixIdx = s.IndexOfAny(new char[] { '-', '+' });
        if (suffixIdx >= 0)
            s = s.Substring(0, suffixIdx);

        return s.Trim();
    }

    private bool IsNewerVersion(string currentRaw, string latestRaw)
    {
        string currentClean = NormalizeVersionString(currentRaw);
        string latestClean = NormalizeVersionString(latestRaw);

        if (Version.TryParse(currentClean, out Version currentVer) &&
            Version.TryParse(latestClean, out Version latestVer))
        {
            return latestVer > currentVer;
        }

        return false;
    }

    private string StripControlChars(string input)
    {
        if (string.IsNullOrEmpty(input))
            return "";

        var sb = new StringBuilder(input.Length);
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (c == '\r' || c == '\n' || c == '\t')
                sb.Append(' ');
            else if (!char.IsControl(c))
                sb.Append(c);
        }
        return sb.ToString();
    }

    private string SanitizeLogText(string input)
    {
        string cleaned = StripControlChars(input).Trim();
        if (cleaned.Length > 300)
            cleaned = cleaned.Substring(0, 300) + "...";
        return cleaned;
    }

    private string SanitizeUserName(string userName)
    {
        string cleaned = StripControlChars(userName).Trim();
        if (cleaned.Length > 64)
            cleaned = cleaned.Substring(0, 64);
        return cleaned;
    }

    private void SafeSendMessage(string message)
    {
        if (string.IsNullOrEmpty(message))
            return;

        string sanitized = StripControlChars(message).Trim();
        if (string.IsNullOrEmpty(sanitized))
            return;

        if (sanitized.StartsWith("/", StringComparison.Ordinal) || sanitized.StartsWith(".", StringComparison.Ordinal))
            sanitized = "[Bankheist] " + sanitized;

        if (sanitized.Length > MaxChatMessageLength)
            sanitized = sanitized.Substring(0, MaxChatMessageLength);

        try
        {
            CPH.SendMessage(sanitized, true);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Could not send chat notification (Twitch chat may not be connected yet): {SanitizeLogText(ex.Message)}");
        }
    }

    private bool IsConfigBoolTrue(string key, bool defaultValue)
    {
        string raw = GetConfigString(key, defaultValue ? "true" : "false").Trim().ToLowerInvariant();
        if (raw == "true" || raw == "1" || raw == "yes")
            return true;
        if (raw == "false" || raw == "0" || raw == "no")
            return false;
        return defaultValue;
    }

    private void ProcessStatus(string usedCommand, int joinTimeSec, int cooldownSec, long minBet, long maxBet, string lang)
    {
        string userId = GetArgString("userId");
        string userName = SanitizeUserName(GetArgString("user"));
        bool isLobbyActive = CPH.GetGlobalVar<bool>(VarHeistActive, false);

        if (isLobbyActive)
        {
            var participants = LoadParticipants();
            string rawIsoTime = CPH.GetGlobalVar<string>(VarStartTimeIso, false);
            int remainingSec = joinTimeSec;

            if (TryParseIsoUtc(rawIsoTime, out DateTime startTimeUtc))
            {
                int elapsed = (int)(GetUtcNow() - startTimeUtc).TotalSeconds;
                remainingSec = Math.Max(0, joinTimeSec - elapsed);
            }

            long totalBet = 0;
            long userBet = 0;
            string currentKey = BuildParticipantKey(userId, userName);

            foreach (var kvp in participants)
            {
                var participant = kvp.Value;
                if (participant == null)
                    continue;

                totalBet = SafeAdd(totalBet, participant.Bet);

                bool isSameUser =
                    (!string.IsNullOrEmpty(currentKey) && string.Equals(kvp.Key, currentKey, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(userId) && string.Equals(participant.UserId, userId, StringComparison.Ordinal)) ||
                    (!string.IsNullOrEmpty(userName) && string.Equals(participant.UserName, userName, StringComparison.OrdinalIgnoreCase));

                if (isSameUser)
                    userBet = participant.Bet;
            }

            string pointsWord = Msg("heistWordPoints", lang);
            string notJoined = Msg("heistMsgStatusNotJoined", lang);
            string userBetStr = userBet > 0
                ? userBet.ToString(CultureInfo.InvariantCulture) + " " + pointsWord
                : notJoined;

            string msgActive = Msg("heistMsgStatusActive", lang);
            string msg = msgActive
                .Replace("%remainingTime%", remainingSec.ToString(CultureInfo.InvariantCulture))
                .Replace("%userBet%", userBetStr)
                .Replace("%totalBet%", totalBet.ToString(CultureInfo.InvariantCulture))
                .Replace("%players%", participants.Count.ToString(CultureInfo.InvariantCulture))
                .Replace("%user%", userName)
                .Replace("%command%", usedCommand);

            SafeSendMessage(msg);
            return;
        }

        if (TryGetRemainingCooldown(cooldownSec, out int remainingCooldown))
        {
            string msgCooldown = Msg("heistMsgStatusCooldown", lang);
            SafeSendMessage(
                msgCooldown
                    .Replace("%cooldown%", remainingCooldown.ToString(CultureInfo.InvariantCulture))
                    .Replace("%command%", usedCommand));
            return;
        }

        string msgIdle = Msg("heistMsgStatusIdle", lang);
        SafeSendMessage(
            msgIdle
                .Replace("%command%", usedCommand)
                .Replace("%user%", userName)
                .Replace("%min%", minBet.ToString(CultureInfo.InvariantCulture))
                .Replace("%max%", maxBet.ToString(CultureInfo.InvariantCulture)));
    }

    private void SyncSettingsFromArgs(string lang)
    {
        GetPointsSystem();
        SyncOptionalStringArg("heistPointsVariable");
        SyncOptionalLongArg("heistDefaultPoints");
        SyncOptionalLongArg("heistMinBet");
        SyncOptionalLongArg("heistMaxBet");
        SyncOptionalIntArg("heistMinParticipants");
        SyncOptionalDoubleArg("heistWinMultiplier");
        SyncOptionalIntArg("heistJoinTime");
        SyncOptionalIntArg("heistHeistDuration");
        SyncOptionalIntArg("heistGetawayDuration");
        SyncOptionalIntArg("heistCooldown");
        SyncOptionalStringArg("heistJoinTimerId");
        SyncOptionalStringArg("heistCooldownTimerId");
        SyncOptionalIntArg("heistChanceBroadcaster");
        SyncOptionalIntArg("heistChanceMod");
        SyncOptionalIntArg("heistChanceVip");
        SyncOptionalIntArg("heistChanceUser");
        SyncOptionalDoubleArg("heistSurvivalBonusPerStep");
        SyncOptionalIntArg("heistSurvivalBonusStepPlayers");
        SyncOptionalStringArg("heistSoundsEnabled");
        SyncOptionalIntArg("heistSoundSfxVolume");
        SyncOptionalIntArg("heistSoundBgmVolume");
        SyncOptionalStringArg("heistSoundStart");
        SyncOptionalStringArg("heistSoundAbort");
        SyncOptionalStringArg("heistSoundSuccess");
        SyncOptionalStringArg("heistSoundPartial");
        SyncOptionalStringArg("heistSoundFailed");
        SyncOptionalStringArg("heistSoundBgmWaiting");
        SyncOptionalStringArg("heistSoundBgmHeist");
        SyncOptionalStringArg("heistSoundBgmGetaway");
        SyncOptionalStringArg("heistStreamElementsChannelId");
        SyncOptionalStringArg("heistStreamElementsJwt");
        SyncOptionalIntArg("heistPointsApiTimeoutMs");
        SyncOptionalStringArg("heistDebugApiErrors");
        SyncOptionalStringArg("heistCheckForUpdates");
        SyncOptionalStringArg("heistUpdateNotifyChat");

        // Handle heistWordPoints explicitly: non-empty persists, explicitly empty arg resets to language default
        if (CPH.TryGetArg("heistWordPoints", out object rawWordObj))
        {
            string wordVal = rawWordObj != null ? rawWordObj.ToString().Trim() : "";
            if (!string.IsNullOrEmpty(wordVal))
                CPH.SetGlobalVar(VarWordPoints, wordVal, true);
            else
                CPH.UnsetGlobalVar(VarWordPoints, true);
        }

        // In custom mode, persist all custom message arguments so timer callbacks (ExecuteHeist / ResetCooldown) use them
        if (NormalizeLanguage(lang) == "custom")
        {
            foreach (string key in MessageKeys)
                SyncOptionalStringArg(key);
        }
    }

    private void RunFullSetup(string usedCommand, string lang)
    {
        SafeSendMessage(Msg("heistMsgSetupStarted", lang));

        GetLanguage();
        GetPointsSystem();
        GetConfigString("heistPointsVariable", "userPoints");
        GetConfigLong("heistDefaultPoints", 1000);
        GetConfigLong("heistMinBet", 50);
        GetConfigLong("heistMaxBet", 10000);
        GetConfigInt("heistMinParticipants", 1);
        GetConfigDouble("heistWinMultiplier", 1.8);
        int joinTime = Math.Max(1, GetConfigInt("heistJoinTime", 60));
        int cooldownTime = Math.Max(0, GetConfigInt("heistCooldown", 300));
        string joinTimerId = GetConfigString("heistJoinTimerId", "").Trim();
        string cooldownTimerId = GetConfigString("heistCooldownTimerId", "").Trim();
        GetConfigInt("heistChanceBroadcaster", 95);
        GetConfigInt("heistChanceMod", 80);
        GetConfigInt("heistChanceVip", 70);
        GetConfigInt("heistChanceUser", 50);
        GetConfigString("heistStreamElementsChannelId", "");
        GetConfigString("heistStreamElementsJwt", "");
        GetConfigInt("heistPointsApiTimeoutMs", 7000);
        GetConfigString("heistDebugApiErrors", "false");
        GetConfigString("heistCheckForUpdates", "true");
        GetConfigString("heistUpdateNotifyChat", "true");
        CPH.SetGlobalVar(VarScriptVersion, ScriptVersion, true);

        ClearLobbyState();
        lock (StateLock)
        {
            CPH.SetGlobalVar(VarCooldownActive, false, false);
        }

        ConfigureTimerInterval(joinTimerId, joinTime);
        if (cooldownTime > 0)
            ConfigureTimerInterval(cooldownTimerId, cooldownTime);

        StopTimer(joinTimerId, DefaultJoinTimerName);
        StopTimer(cooldownTimerId, DefaultCooldownTimerName);

        SafeSendMessage(Msg("heistMsgSetupCompleted", lang));

        if (IsConfigBoolTrue("heistCheckForUpdates", true))
            RunUpdateCheck(usedCommand, lang, isManualCommand: false);
    }

    private Dictionary<string, HeistParticipant> LoadParticipants()
    {
        try
        {
            string json = CPH.GetGlobalVar<string>(VarParticipants, false);
            if (string.IsNullOrEmpty(json))
                return new Dictionary<string, HeistParticipant>(StringComparer.OrdinalIgnoreCase);

            var parsed = JsonConvert.DeserializeObject<Dictionary<string, HeistParticipant>>(json);
            if (parsed != null)
                return new Dictionary<string, HeistParticipant>(parsed, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] Failed to deserialize participants: {SanitizeLogText(ex.Message)}");
        }

        return new Dictionary<string, HeistParticipant>(StringComparer.OrdinalIgnoreCase);
    }

    private void SaveParticipants(Dictionary<string, HeistParticipant> participants)
    {
        try
        {
            string json = JsonConvert.SerializeObject(participants);
            CPH.SetGlobalVar(VarParticipants, json, false);
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] Failed to serialize participants: {SanitizeLogText(ex.Message)}");
        }
    }

    private void ClearLobbyState()
    {
        lock (StateLock)
        {
            CPH.SetGlobalVar(VarHeistActive, false, false);
            CPH.UnsetGlobalVar(VarParticipants, false);
            CPH.UnsetGlobalVar(VarStartTimeIso, false);
        }
    }

    private bool TryGetRemainingCooldown(int cooldownSeconds, out int remainingSeconds)
    {
        remainingSeconds = 0;
        bool isCooldown = CPH.GetGlobalVar<bool>(VarCooldownActive, false);
        if (!isCooldown)
            return false;

        if (cooldownSeconds <= 0)
        {
            ResetCooldownInternal(false);
            return false;
        }

        string rawLastRun = CPH.GetGlobalVar<string>(VarLastRunIso, true);
        int remaining = cooldownSeconds;

        if (TryParseIsoUtc(rawLastRun, out DateTime lastRunUtc))
        {
            int elapsed = (int)(GetUtcNow() - lastRunUtc).TotalSeconds;
            remaining = cooldownSeconds - elapsed;
            if (remaining <= 0)
            {
                ResetCooldownInternal(false);
                return false;
            }
        }

        remainingSeconds = remaining;
        return true;
    }

    private string BuildParticipantKey(string userId, string userName)
    {
        if (!string.IsNullOrEmpty(userId))
            return "id:" + userId;
        if (!string.IsNullOrEmpty(userName))
            return "name:" + userName.Trim().ToLowerInvariant();
        return "";
    }

    private string GetCurrentUserRole()
    {
        if (IsCurrentUserBroadcaster())
            return RoleBroadcaster;
        if (IsCurrentUserMod())
            return RoleMod;
        if (IsCurrentUserVip())
            return RoleVip;
        return RoleUser;
    }

    private int GetSurvivalChanceForRole(string role, int chanceBroadcaster, int chanceMod, int chanceVip, int chanceUser)
    {
        if (string.Equals(role, RoleBroadcaster, StringComparison.OrdinalIgnoreCase))
            return chanceBroadcaster;
        if (string.Equals(role, RoleMod, StringComparison.OrdinalIgnoreCase))
            return chanceMod;
        if (string.Equals(role, RoleVip, StringComparison.OrdinalIgnoreCase))
            return chanceVip;
        return chanceUser;
    }

    private int ClampPercentage(int value)
    {
        if (value < 0)
            return 0;
        if (value > 100)
            return 100;
        return value;
    }

    private double ClampSurvivalBonus(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value) || value < 0.0)
            return 0.0;
        if (value > 1.0)
            return 1.0;
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    private double CalculateCrewSurvivalBonus(int participantCount, double bonusPerStep, int stepPlayers)
    {
        int additionalPlayers = Math.Max(0, participantCount - 1);
        int safeStep = Math.Max(1, stepPlayers);
        int steps = additionalPlayers / safeStep;
        return Math.Round(steps * ClampSurvivalBonus(bonusPerStep), 2, MidpointRounding.AwayFromZero);
    }

    private double CalculateEffectiveSurvivalChance(int baseChance, int participantCount, double bonusPerStep, int stepPlayers)
    {
        double bonus = CalculateCrewSurvivalBonus(participantCount, bonusPerStep, stepPlayers);
        double effective = ClampPercentage(baseChance) + bonus;
        return effective > 100.0 ? 100.0 : effective;
    }

    private int NextRandomPercent()
    {
        lock (RngLock)
        {
            return Rng.Next(1, 101);
        }
    }

    private double NextRandomPercentDouble()
    {
        lock (RngLock)
        {
            return Rng.NextDouble() * 100.0;
        }
    }

    private long CalculatePayout(long bet, double winMultiplier)
    {
        double raw = Math.Round(bet * winMultiplier, MidpointRounding.AwayFromZero);
        if (double.IsNaN(raw) || double.IsInfinity(raw) || raw >= long.MaxValue)
            return long.MaxValue;
        if (raw <= 0)
            return 0;
        return (long)raw;
    }

    private long SafeAdd(long a, long b)
    {
        if (b > 0 && a > long.MaxValue - b)
            return long.MaxValue;
        return a + b;
    }

    private bool TryParseIsoUtc(string raw, out DateTime utcTime)
    {
        utcTime = DateTime.MinValue;
        if (string.IsNullOrEmpty(raw))
            return false;

        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
        {
            utcTime = parsed.Kind == DateTimeKind.Utc ? parsed : parsed.ToUniversalTime();
            return true;
        }

        return false;
    }

    // =========================================================================
    // AUDIO ENGINE (DEDICATED STA WPF MEDIAPLAYER FOR SFX & BGM LOOPS)
    // =========================================================================
    private static readonly object AudioLock = new object();
    private static Thread AudioThread;
    private static Dispatcher AudioDispatcher;
    private static MediaPlayer SfxPlayer;
    private static MediaPlayer BgmPlayer;
    private static MediaPlayer PreviewPlayer;
    private static bool BgmLoopActive;
    private static bool PreviewLoopActive;

    public void Dispose()
    {
        try
        {
            ShutdownAudioEngine();
        }
        catch { }
    }

    private bool WaitPhaseInterruptible(int durationSeconds)
    {
        if (durationSeconds <= 0)
            return !HeistAbortRequested;

        DateTime endUtc = GetUtcNow().AddSeconds(durationSeconds);
        while (GetUtcNow() < endUtc)
        {
            if (HeistAbortRequested)
                return false;
            Thread.Sleep(200);
        }
        return !HeistAbortRequested;
    }

    private Dispatcher EnsureAudioDispatcher()
    {
        lock (AudioLock)
        {
            if (AudioDispatcher != null && !AudioDispatcher.HasShutdownStarted && !AudioDispatcher.HasShutdownFinished && AudioThread != null && AudioThread.IsAlive)
                return AudioDispatcher;

            var ready = new ManualResetEventSlim(false);
            Dispatcher createdDispatcher = null;
            var t = new Thread(delegate ()
            {
                try
                {
                    createdDispatcher = Dispatcher.CurrentDispatcher;
                    SfxPlayer = new MediaPlayer();
                    BgmPlayer = new MediaPlayer();
                    PreviewPlayer = new MediaPlayer();

                    BgmPlayer.MediaEnded += delegate
                    {
                        try
                        {
                            if (BgmLoopActive && BgmPlayer != null)
                            {
                                BgmPlayer.Position = TimeSpan.Zero;
                                BgmPlayer.Play();
                            }
                        }
                        catch { }
                    };

                    PreviewPlayer.MediaEnded += delegate
                    {
                        try
                        {
                            if (PreviewLoopActive && PreviewPlayer != null)
                            {
                                PreviewPlayer.Position = TimeSpan.Zero;
                                PreviewPlayer.Play();
                            }
                        }
                        catch { }
                    };
                }
                catch { }
                finally
                {
                    ready.Set();
                }

                if (createdDispatcher != null)
                {
                    try { Dispatcher.Run(); }
                    catch { }
                }
            });

            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            ready.Wait(3000);
            AudioThread = t;
            AudioDispatcher = createdDispatcher;
            return AudioDispatcher;
        }
    }

    private void ShutdownAudioEngine()
    {
        Dispatcher disp;
        lock (AudioLock)
        {
            disp = AudioDispatcher;
            AudioDispatcher = null;
            AudioThread = null;
        }

        if (disp != null && !disp.HasShutdownStarted)
        {
            try
            {
                disp.BeginInvoke(new Action(delegate
                {
                    try { BgmLoopActive = false; if (BgmPlayer != null) { BgmPlayer.Stop(); BgmPlayer.Close(); } } catch { }
                    try { if (SfxPlayer != null) { SfxPlayer.Stop(); SfxPlayer.Close(); } } catch { }
                    try { PreviewLoopActive = false; if (PreviewPlayer != null) { PreviewPlayer.Stop(); PreviewPlayer.Close(); } } catch { }
                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                }));
            }
            catch { }
        }
    }

    private bool TryBuildAudioUri(string filePath, out Uri uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        string resolved = ResolveAudioFilePath(filePath);
        if (string.IsNullOrWhiteSpace(resolved) || !File.Exists(resolved))
            return false;

        try
        {
            uri = new Uri(Path.GetFullPath(resolved), UriKind.Absolute);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void PlayConfiguredSfx(string settingKey)
    {
        try
        {
            if (!IsConfigBoolTrue("heistSoundsEnabled", true))
                return;

            string path = GetOptionalConfigString(settingKey);
            if (string.IsNullOrWhiteSpace(path))
                return;

            int vol = ClampPercentage(GetConfigInt("heistSoundSfxVolume", 80));
            PlaySfxFile(path, vol);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] SFX playback warning ({settingKey}): {SanitizeLogText(ex.Message)}");
        }
    }

    private void PlayConfiguredBgm(string settingKey)
    {
        try
        {
            if (!IsConfigBoolTrue("heistSoundsEnabled", true))
            {
                StopBgmAudio();
                return;
            }

            string path = GetOptionalConfigString(settingKey);
            if (string.IsNullOrWhiteSpace(path))
            {
                StopBgmAudio();
                return;
            }

            int vol = ClampPercentage(GetConfigInt("heistSoundBgmVolume", 40));
            PlayBgmFile(path, vol);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] BGM playback warning ({settingKey}): {SanitizeLogText(ex.Message)}");
        }
    }

    private void PlaySfxFile(string filePath, int volumePercent)
    {
        if (!TryBuildAudioUri(filePath, out Uri uri))
        {
            if (!string.IsNullOrWhiteSpace(filePath))
                CPH.LogWarn($"[Bankheist] Sound file not found: {SanitizeLogText(filePath)}");
            return;
        }

        Dispatcher disp = EnsureAudioDispatcher();
        if (disp == null)
            return;

        double vol = ClampPercentage(volumePercent) / 100.0;
        disp.BeginInvoke(new Action(delegate
        {
            try
            {
                if (SfxPlayer == null) SfxPlayer = new MediaPlayer();
                SfxPlayer.Stop();
                SfxPlayer.Close();
                SfxPlayer.Open(uri);
                SfxPlayer.Volume = vol;
                SfxPlayer.Play();
            }
            catch (Exception ex)
            {
                CPH.LogWarn($"[Bankheist] Failed to play SFX: {SanitizeLogText(ex.Message)}");
            }
        }));
    }

    private void PlayBgmFile(string filePath, int volumePercent)
    {
        if (!TryBuildAudioUri(filePath, out Uri uri))
        {
            if (!string.IsNullOrWhiteSpace(filePath))
                CPH.LogWarn($"[Bankheist] BGM file not found: {SanitizeLogText(filePath)}");
            StopBgmAudio();
            return;
        }

        Dispatcher disp = EnsureAudioDispatcher();
        if (disp == null)
            return;

        double vol = ClampPercentage(volumePercent) / 100.0;
        disp.BeginInvoke(new Action(delegate
        {
            try
            {
                if (BgmPlayer == null) BgmPlayer = new MediaPlayer();
                BgmLoopActive = false;
                BgmPlayer.Stop();
                BgmPlayer.Close();
                BgmPlayer.Open(uri);
                BgmPlayer.Volume = vol;
                BgmLoopActive = true;
                BgmPlayer.Play();
            }
            catch (Exception ex)
            {
                BgmLoopActive = false;
                CPH.LogWarn($"[Bankheist] Failed to play BGM: {SanitizeLogText(ex.Message)}");
            }
        }));
    }

    private void StopBgmAudio()
    {
        Dispatcher disp;
        lock (AudioLock) { disp = AudioDispatcher; }
        if (disp == null || disp.HasShutdownStarted)
            return;

        disp.BeginInvoke(new Action(delegate
        {
            try
            {
                BgmLoopActive = false;
                if (BgmPlayer != null)
                {
                    BgmPlayer.Stop();
                    BgmPlayer.Close();
                }
            }
            catch { }
        }));
    }

    private void PreviewAudioFile(string filePath, int volumePercent, bool loop)
    {
        if (!TryBuildAudioUri(filePath, out Uri uri))
            return;

        Dispatcher disp = EnsureAudioDispatcher();
        if (disp == null)
            return;

        double vol = ClampPercentage(volumePercent) / 100.0;
        disp.BeginInvoke(new Action(delegate
        {
            try
            {
                if (PreviewPlayer == null) PreviewPlayer = new MediaPlayer();
                PreviewLoopActive = false;
                PreviewPlayer.Stop();
                PreviewPlayer.Close();
                PreviewPlayer.Open(uri);
                PreviewPlayer.Volume = vol;
                PreviewLoopActive = loop;
                PreviewPlayer.Play();
            }
            catch { }
        }));
    }

    private void StopPreviewAudio()
    {
        Dispatcher disp;
        lock (AudioLock) { disp = AudioDispatcher; }
        if (disp == null || disp.HasShutdownStarted)
            return;

        disp.BeginInvoke(new Action(delegate
        {
            try
            {
                PreviewLoopActive = false;
                if (PreviewPlayer != null)
                {
                    PreviewPlayer.Stop();
                    PreviewPlayer.Close();
                }
            }
            catch { }
        }));
    }

    private void StopAllAudio()
    {
        Dispatcher disp;
        lock (AudioLock) { disp = AudioDispatcher; }
        if (disp == null || disp.HasShutdownStarted)
            return;

        disp.BeginInvoke(new Action(delegate
        {
            try { BgmLoopActive = false; if (BgmPlayer != null) { BgmPlayer.Stop(); BgmPlayer.Close(); } } catch { }
            try { if (SfxPlayer != null) { SfxPlayer.Stop(); SfxPlayer.Close(); } } catch { }
            try { PreviewLoopActive = false; if (PreviewPlayer != null) { PreviewPlayer.Stop(); PreviewPlayer.Close(); } } catch { }
        }));
    }

    // =========================================================================
    // TIMER HELPERS
    // =========================================================================
    private void StartTimer(string timerId, string fallbackTimerName, int intervalSeconds)
    {
        if (!string.IsNullOrEmpty(timerId))
        {
            CPH.DisableTimerById(timerId);
            ConfigureTimerInterval(timerId, intervalSeconds);
            CPH.EnableTimerById(timerId);
        }
        else
        {
            CPH.DisableTimer(fallbackTimerName);
            CPH.EnableTimer(fallbackTimerName);
        }
    }

    private void StopTimer(string timerId, string fallbackTimerName)
    {
        if (!string.IsNullOrEmpty(timerId))
            CPH.DisableTimerById(timerId);
        else
            CPH.DisableTimer(fallbackTimerName);
    }

    private void ConfigureTimerInterval(string timerId, int intervalSeconds)
    {
        if (!string.IsNullOrEmpty(timerId) && intervalSeconds > 0)
            CPH.SetTimerInterval(timerId, intervalSeconds);
    }

    // =========================================================================
    // POINTS SYSTEM ADAPTERS
    // heistPointsSystem values: streamerbot, streamelements
    // =========================================================================
    private string GetPointsSystem()
    {
        BankheistSettings settings = GetLoadedSettings();
        if (settings != null && !string.IsNullOrEmpty(settings.PointsSystem))
            return NormalizePointsSystem(settings.PointsSystem);

        string argSystem = GetArgString("heistPointsSystem");
        string globalSystem = GetGlobalStringRaw("heistPointsSystem");
        if (!string.IsNullOrEmpty(argSystem))
            return NormalizePointsSystem(argSystem);
        if (!string.IsNullOrEmpty(globalSystem))
            return NormalizePointsSystem(globalSystem);

        return "streamerbot";
    }

    private string NormalizePointsSystem(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return "streamerbot";

        string s = raw.Trim().ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "");
        if (s == "streamelements" || s == "streamelement" || s == "elements" || s == "se")
            return "streamelements";

        return "streamerbot";
    }

    private long GetUserPoints(string userId, string userName, string varName, long defaultPointsIfMissing)
    {
        string system = GetPointsSystem();
        if (system == "streamelements")
            return GetStreamElementsPoints(userName);

        return GetStreamerBotUserPoints(userId, userName, varName, defaultPointsIfMissing);
    }

    private bool TryDeductUserPoints(string userId, string userName, string varName, long currentPoints, long amount)
    {
        if (amount <= 0)
            return true;

        string system = GetPointsSystem();
        if (system == "streamelements")
            return StreamElementsAdjustPoints(userName, -amount);

        return SetStreamerBotUserPoints(userId, userName, varName, Math.Max(0, currentPoints - amount));
    }

    private bool AddUserPoints(string userId, string userName, string varName, long amount)
    {
        if (amount <= 0)
            return true;

        string system = GetPointsSystem();
        DebugLog($"AddUserPoints: user='{userName}', amount={amount}, system='{system}'.");

        if (system == "streamelements")
            return StreamElementsAdjustPoints(userName, amount);

        long current = GetStreamerBotUserPoints(userId, userName, varName, 0);
        if (current < 0)
            return false;

        return SetStreamerBotUserPoints(userId, userName, varName, SafeAdd(current, amount));
    }

    private long GetStreamerBotUserPoints(string userId, string userName, string varName, long defaultPointsIfMissing)
    {
        try
        {
            if (!string.IsNullOrEmpty(userId))
            {
                string rawById = CPH.GetTwitchUserVarById<string>(userId, varName, true);
                if (!string.IsNullOrEmpty(rawById) && TryConvertToLong(rawById, out long parsedById))
                    return parsedById;
            }

            if (!string.IsNullOrEmpty(userName))
            {
                string rawByName = CPH.GetTwitchUserVar<string>(userName, varName, true);
                if (!string.IsNullOrEmpty(rawByName) && TryConvertToLong(rawByName, out long parsedByName))
                    return parsedByName;
            }

            if (!SetStreamerBotUserPoints(userId, userName, varName, defaultPointsIfMissing))
                return -1;

            return defaultPointsIfMissing;
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] Error reading Streamer.bot user points for '{userName}': {ex.Message}");
            return -1;
        }
    }

    private bool SetStreamerBotUserPoints(string userId, string userName, string varName, long amount)
    {
        try
        {
            if (!string.IsNullOrEmpty(userId))
            {
                CPH.SetTwitchUserVarById(userId, varName, amount, true);
                return true;
            }

            if (!string.IsNullOrEmpty(userName))
            {
                CPH.SetTwitchUserVar(userName, varName, amount, true);
                return true;
            }

            CPH.LogError("[Bankheist] Cannot set Streamer.bot user points: both userId and userName are empty.");
            return false;
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] Error writing Streamer.bot user points for '{userName}': {ex.Message}");
            return false;
        }
    }

    private long GetStreamElementsPoints(string userName)
    {
        string channelId = GetConfigString("heistStreamElementsChannelId", "").Trim();
        string jwt = GetStreamElementsJwt();
        string user = NormalizeApiUserName(userName);

        if (string.IsNullOrEmpty(channelId) || string.IsNullOrEmpty(jwt) || string.IsNullOrEmpty(user))
        {
            CPH.LogWarn("[Bankheist] StreamElements points selected, but channel ID, JWT, or username is missing.");
            return -1;
        }

        string url = "https://api.streamelements.com/kappa/v2/points/" + UrlEncode(channelId) + "/" + UrlEncode(user);
        string json = HttpRequest("GET", url, null, "application/json", jwt);
        if (string.IsNullOrEmpty(json))
            return -1;

        return ExtractJsonLong(json, "points", -1);
    }

    private bool StreamElementsAdjustPoints(string userName, long delta)
    {
        string channelId = GetConfigString("heistStreamElementsChannelId", "").Trim();
        string jwt = GetStreamElementsJwt();
        string user = NormalizeApiUserName(userName);

        if (string.IsNullOrEmpty(channelId) || string.IsNullOrEmpty(jwt) || string.IsNullOrEmpty(user))
        {
            CPH.LogWarn("[Bankheist] StreamElements adjustment failed: channel ID, JWT, or username is missing.");
            return false;
        }

        string url = "https://api.streamelements.com/kappa/v2/points/"
            + UrlEncode(channelId) + "/"
            + UrlEncode(user) + "/"
            + delta.ToString(CultureInfo.InvariantCulture);

        string json = HttpRequest("PUT", url, null, null, jwt);
        DebugLog($"StreamElementsAdjustPoints: user='{user}', delta={delta}, result={(json != null ? "Success" : "Failed")}");
        return json != null;
    }

    private string HttpRequest(string method, string url, string body, string contentType, string bearerToken)
    {
        try
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch
            {
                // Ignore if OS/runtime restricts manual TLS configuration
            }

            int timeoutMs = Math.Max(1000, GetConfigInt("heistPointsApiTimeoutMs", 7000));
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = method;
            request.Accept = "application/json";
            request.UserAgent = "Streamer.bot Bankheist";
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;

            if (!string.IsNullOrEmpty(bearerToken))
                request.Headers["Authorization"] = "Bearer " + bearerToken;

            if (body != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(body);
                if (!string.IsNullOrEmpty(contentType))
                    request.ContentType = contentType;
                request.ContentLength = bytes.Length;

                if (bytes.Length > 0)
                {
                    using (Stream stream = request.GetRequestStream())
                    {
                        stream.Write(bytes, 0, bytes.Length);
                    }
                }
            }

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var responseStream = response.GetResponseStream())
            {
                if (responseStream == null)
                    return "";

                using (var reader = new StreamReader(responseStream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
        }
        catch (WebException ex)
        {
            string responseText = "";
            try
            {
                if (ex.Response != null)
                {
                    using (var errStream = ex.Response.GetResponseStream())
                    {
                        if (errStream != null)
                        {
                            using (var reader = new StreamReader(errStream, Encoding.UTF8))
                            {
                                responseText = reader.ReadToEnd();
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore secondary stream read errors
            }

            CPH.LogError($"[Bankheist] HTTP {method} failed: {ex.Message}{(string.IsNullOrEmpty(responseText) ? "" : " | " + responseText)}");
            return null;
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] HTTP {method} failed: {ex.Message}");
            return null;
        }
    }

    private string NormalizeApiUserName(string userName)
    {
        if (string.IsNullOrEmpty(userName))
            return "";

        string s = userName.Trim();
        if (s.StartsWith("@", StringComparison.Ordinal))
            s = s.Substring(1);

        return s.ToLowerInvariant();
    }

    private string UrlEncode(string value)
    {
        return Uri.EscapeDataString(value ?? "");
    }

    private long ExtractJsonLong(string json, string fieldName, long fallback)
    {
        if (string.IsNullOrEmpty(json))
            return fallback;

        try
        {
            JObject obj = JObject.Parse(json);
            JToken token = obj[fieldName];
            if (token != null && TryConvertToLong(token.ToString(), out long value))
                return value;
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] Failed to parse JSON field '{fieldName}': {ex.Message}");
        }

        return fallback;
    }

    private void DebugLog(string message)
    {
        string debug = GetOptionalConfigString("heistDebugApiErrors").ToLowerInvariant();
        if (debug == "true" || debug == "1" || debug == "yes")
            CPH.LogInfo("[Bankheist Debug] " + message);
    }

    // =========================================================================
    // LANGUAGE / MESSAGE HELPERS
    // =========================================================================
    private string GetLanguage()
    {
        BankheistSettings settings = GetLoadedSettings();
        if (settings != null && !string.IsNullOrEmpty(settings.Language))
            return NormalizeLanguage(settings.Language);

        string argLang = GetArgString("heistLanguage");
        if (!string.IsNullOrEmpty(argLang))
            return NormalizeLanguage(argLang);

        string globalLang = GetGlobalStringRaw(VarLanguage);
        if (string.IsNullOrEmpty(globalLang))
            globalLang = GetGlobalStringRaw("heistLanguage");
        if (!string.IsNullOrEmpty(globalLang))
            return NormalizeLanguage(globalLang);

        return DetectSystemLanguage();
    }

    protected virtual string GetOsCultureName()
    {
        try
        {
            string name = CultureInfo.CurrentUICulture != null ? CultureInfo.CurrentUICulture.Name : null;
            if (!string.IsNullOrWhiteSpace(name)) return name;
            name = CultureInfo.InstalledUICulture != null ? CultureInfo.InstalledUICulture.Name : null;
            if (!string.IsNullOrWhiteSpace(name)) return name;
        }
        catch { }
        return "en";
    }

    private string DetectSystemLanguage()
    {
        string raw = (GetOsCultureName() ?? "").Trim().ToLowerInvariant().Replace('_', '-');
        if (string.IsNullOrEmpty(raw)) return "en";
        if (raw.StartsWith("de")) return "de";
        if (raw.StartsWith("en")) return "en";
        if (raw.StartsWith("es")) return "es";
        if (raw.StartsWith("fr")) return "fr";
        if (raw.StartsWith("pt")) return "pt-br";
        if (raw.StartsWith("tr")) return "tr";
        if (raw.StartsWith("nl")) return "nl";
        if (raw.StartsWith("pl")) return "pl";
        return "en";
    }

    private string ResolveGuiLanguage(string configuredLang)
    {
        string lang = string.IsNullOrWhiteSpace(configuredLang)
            ? DetectSystemLanguage()
            : NormalizeLanguage(configuredLang);
        return lang == "custom" ? "en" : lang;
    }

    private int GetGuiLangIndex(string guiLang)
    {
        switch ((guiLang ?? "en").Trim().ToLowerInvariant())
        {
            case "de": return 0;
            case "en": return 1;
            case "es": return 2;
            case "fr": return 3;
            case "pt-br": return 4;
            case "tr": return 5;
            case "nl": return 6;
            case "pl": return 7;
            default: return 1;
        }
    }

    // Order: [0]=de, [1]=en, [2]=es, [3]=fr, [4]=pt-br, [5]=tr, [6]=nl, [7]=pl
    private static readonly Dictionary<string, string[]> GuiTexts = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["win.title"] = new[] { "Bankheist — Einstellungen", "Bankheist — Settings", "Bankheist — Configuración", "Bankheist — Paramètres", "Bankheist — Configurações", "Bankheist — Ayarlar", "Bankheist — Instellingen", "Bankheist — Ustawienia" },
        ["header.title"] = new[] { "💰 Bankheist Einstellungen", "💰 Bankheist Settings", "💰 Configuración de Bankheist", "💰 Paramètres Bankheist", "💰 Configurações Bankheist", "💰 Bankheist Ayarları", "💰 Bankheist Instellingen", "💰 Ustawienia Bankheist" },
        ["nav.tab0"] = new[] { "1. Gameplay & Rollen", "1. Gameplay & Roles", "1. Juego y roles", "1. Gameplay & Rôles", "1. Jogabilidade e funções", "1. Oynanış & Roller", "1. Gameplay & Rollen", "1. Rozgrywka i role" },
        ["nav.tab1"] = new[] { "2. Punktesystem", "2. Points System", "2. Sistema de puntos", "2. Système de points", "2. Sistema de pontos", "2. Puan Sistemi", "2. Puntensysteem", "2. System punktów" },
        ["nav.tab2"] = new[] { "3. Sprache & Texte", "3. Language & Texts", "3. Idioma y textos", "3. Langue & Textes", "3. Idioma e textos", "3. Dil ve Metinler", "3. Taal & Teksten", "3. Język i teksty" },
        ["nav.tab3"] = new[] { "4. Update & Kanal", "4. Update & Channel", "4. Actualización y canal", "4. Mise à jour & Canal", "4. Atualização e canal", "4. Güncelleme & Kanal", "4. Update & Kanaal", "4. Aktualizacje i kanał" },
        ["nav.tab4"] = new[] { "5. System & Status", "5. System & Status", "5. Sistema y estado", "5. Système & Statut", "5. Sistema e status", "5. Sistem ve Durum", "5. Systeem & Status", "5. System i status" },
        ["nav.tab5"] = new[] { "6. Changelog", "6. Changelog", "6. Registro de cambios", "6. Journal des modifications", "6. Registro de alterações", "6. Değişiklik Günlüğü", "6. Changelog", "6. Dziennik zmian" },

        ["footer.defaults"] = new[] { "↺ Standardwerte", "↺ Defaults", "↺ Valores predeterminados", "↺ Valeurs par défaut", "↺ Padrões", "↺ Varsayılanlar", "↺ Standaardwaarden", "↺ Domyślne" },
        ["footer.close"] = new[] { "Schließen", "Close", "Cerrar", "Fermer", "Fechar", "Kapat", "Sluiten", "Zamknij" },
        ["footer.save"] = new[] { "💾 Speichern", "💾 Save", "💾 Guardar", "💾 Enregistrer", "💾 Salvar", "💾 Kaydet", "💾 Opslaan", "💾 Zapisz" },

        ["sub.general"] = new[] { "⚙️ Allgemein", "⚙️ General", "⚙️ General", "⚙️ Général", "⚙️ Geral", "⚙️ Genel", "⚙️ Algemeen", "⚙️ Ogólne" },
        ["sub.sounds"] = new[] { "🔊 Sounds & Audio", "🔊 Sounds & Audio", "🔊 Sonidos y audio", "🔊 Sons & Audio", "🔊 Sons e áudio", "🔊 Sesler & Ses", "🔊 Geluiden & Audio", "🔊 Dźwięki i audio" },
        ["sub.advanced"] = new[] { "🔧 Erweitert (Variablen)", "🔧 Advanced (Variables)", "🔧 Avanzado (Variables)", "🔧 Avancé (Variables)", "🔧 Avançado (Variáveis)", "🔧 Gelişmiş (Değişkenler)", "🔧 Geavanceerd (Variabelen)", "🔧 Zaawansowane (Zmienne)" },

        ["t1.betsCard"] = new[] { "🎯 EINSÄTZE & ZEITEN", "🎯 BETS & TIMERS", "🎯 APUESTAS Y TIEMPOS", "🎯 MISES & MINUTEURS", "🎯 APOSTAS E TEMPOS", "🎯 BAHİSLER & SÜRELER", "🎯 INZETTEN & TIMERS", "🎯 STAWKI I CZASY" },
        ["t1.chancesCard"] = new[] { "🛡️ ÜBERLEBENSCHANCEN NACH ROLLE (0 – 100 %)", "🛡️ SURVIVAL CHANCES BY ROLE (0 – 100 %)", "🛡️ PROBABILIDAD POR ROL (0 – 100 %)", "🛡️ CHANCES DE SURVIE PAR RÔLE (0 – 100 %)", "🛡️ CHANCES DE SOBREVIVÊNCIA POR FUNÇÃO (0 – 100 %)", "🛡️ ROLE GÖRE HAYATTA KALMA (0 – 100 %)", "🛡️ OVERLEVINGSKANS PER ROL (0 – 100 %)", "🛡️ SZANSE PRZEŻYCIA WG ROLI (0 – 100 %)" },
        ["t1.crewCard"] = new[] { "👥 CREW-BONUS (ÜBERLEBENSCHANCE)", "👥 CREW BONUS (SURVIVAL CHANCE)", "👥 BONO DE EQUIPO (SUPERVIVENCIA)", "👥 BONUS D'ÉQUIPE (SURVIE)", "👥 BÔNUS DE EQUIPE (SOBREVIVÊNCIA)", "👥 EKİP BONUSU (HAYATTA KALMA)", "👥 CREW-BONUS (OVERLEVINGSKANS)", "👥 BONUS EKIPY (PRZEŻYCIE)" },
        ["t1.soundsEnabled"] = new[] { "🔊 Sounds aktiviert", "🔊 Sounds enabled", "🔊 Sonidos activados", "🔊 Sons activés", "🔊 Sons ativados", "🔊 Sesler etkin", "🔊 Geluiden ingeschakeld", "🔊 Dźwięki włączone" },
        ["t1.sfxVol"] = new[] { "🎬 SFX-Lautstärke", "🎬 SFX Volume", "🎬 Volumen SFX", "🎬 Volume SFX", "🎬 Volume SFX", "🎬 SFX Ses Düzeyi", "🎬 SFX-volume", "🎬 Głośność SFX" },
        ["t1.bgmVol"] = new[] { "🎵 BGM-Lautstärke", "🎵 BGM Volume", "🎵 Volumen BGM", "🎵 Volume BGM", "🎵 Volume BGM", "🎵 BGM Ses Düzeyi", "🎵 BGM-volume", "🎵 Głośność BGM" },
        ["t1.stopSounds"] = new[] { "⏹ Alle stoppen", "⏹ Stop all", "⏹ Detener todo", "⏹ Tout arrêter", "⏹ Parar tudo", "⏹ Tümünü durdur", "⏹ Alles stoppen", "⏹ Zatrzymaj wszystko" },
        ["t1.sfxCard"] = new[] { "🎬 EVENT-SOUNDS (ONE-SHOT SFX)", "🎬 EVENT SOUNDS (ONE-SHOT SFX)", "🎬 SONIDOS DE EVENTO (SFX)", "🎬 SONS D'ÉVÉNEMENT (SFX)", "🎬 SONS DE EVENTO (SFX)", "🎬 OLAY SESLERİ (TEK SEFERLİK SFX)", "🎬 EVENT-GELUIDEN (ONE-SHOT SFX)", "🎬 DŹWIĘKI ZDARZEŃ (SFX)" },
        ["t1.bgmCard"] = new[] { "🎵 HINTERGRUNDMUSIK (AUTO-LOOP BGM)", "🎵 BACKGROUND MUSIC (AUTO-LOOP BGM)", "🎵 MÚSICA DE FONDO (BUCLE BGM)", "🎵 MUSIQUE DE FOND (BOUCLE BGM)", "🎵 MÚSICA DE FUNDO (LOOP BGM)", "🎵 ARKA PLAN MÜZİĞİ (DÖNGÜ BGM)", "🎵 ACHTERGRONDMUZIEK (LOOP BGM)", "🎵 MUZYKA W TLE (PĘTLA BGM)" },

        ["var.searchTip"] = new[] { "Nach Variablenname oder Beschreibung filtern", "Filter by variable name or description", "Filtrar por nombre o descripción", "Filtrer par nom ou description", "Filtrar por nome ou descrição", "Değişken adı veya açıklamaya göre filtrele", "Filter op variabelenaam of beschrijving", "Filtruj po nazwie lub opisie zmiennej" },
        ["var.reload"] = new[] { "🔄 Live laden", "🔄 Reload live", "🔄 Recargar en vivo", "🔄 Recharger", "🔄 Recarregar ao vivo", "🔄 Canlı yükle", "🔄 Live herladen", "🔄 Odśwież na żywo" },
        ["var.listTitle"] = new[] { "📋 STREAMER.BOT GLOBAL VARIABLES (LIVE)", "📋 STREAMER.BOT GLOBAL VARIABLES (LIVE)", "📋 VARIABLES GLOBALES DE STREAMER.BOT (VIVO)", "📋 VARIABLES GLOBALES STREAMER.BOT (LIVE)", "📋 VARIÁVEIS GLOBAIS DO STREAMER.BOT (AO VIVO)", "📋 STREAMER.BOT GLOBAL DEĞİŞKENLER (CANLI)", "📋 STREAMER.BOT GLOBALE VARIABELEN (LIVE)", "📋 ZMIENNE GLOBALNE STREAMER.BOT (NA ŻYWO)" },
        ["var.editTitle"] = new[] { "✏️ WERT KORRIGIEREN / LIVE SETZEN", "✏️ EDIT / SET LIVE VALUE", "✏️ EDITAR / APLICAR VALOR", "✏️ MODIFIER / APPLIQUER EN DIRECT", "✏️ EDITAR / DEFINIR VALOR AO VIVO", "✏️ DEĞERİ DÜZENLE / CANLI AYARLA", "✏️ WAARDE BEWERKEN / LIVE ZETTEN", "✏️ EDYTUJ / USTAW WARTOŚĆ NA ŻYWO" },
        ["var.selectHint"] = new[] { "Wähle links eine Variable aus.", "Select a variable on the left.", "Selecciona una variable a la izquierda.", "Sélectionnez une variable à gauche.", "Selecione uma variável à esquerda.", "Soldan bir değişken seçin.", "Selecteer links een variabele.", "Wybierz zmienną po lewej." },
        ["var.apply"] = new[] { "✅ Live setzen", "✅ Set live", "✅ Aplicar en vivo", "✅ Appliquer", "✅ Definir ao vivo", "✅ Canlı uygula", "✅ Live instellen", "✅ Ustaw na żywo" },
        ["var.reset"] = new[] { "↺ Standard", "↺ Default", "↺ Predeterminado", "↺ Défaut", "↺ Padrão", "↺ Varsayılan", "↺ Standaard", "↺ Domyślna" },
        ["var.customTitle"] = new[] { "➕ Freie Global-Variable setzen", "➕ Set custom global variable", "➕ Establecer variable global libre", "➕ Définir une variable globale libre", "➕ Definir variável global livre", "➕ Özel global değişken ayarla", "➕ Vrije globale variabele instellen", "➕ Ustaw własną zmienną globalną" },
        ["var.customSet"] = new[] { "Setzen", "Set", "Aplicar", "Définir", "Definir", "Ayarla", "Instellen", "Ustaw" },

        ["t2.providerCard"] = new[] { "🏦 PUNKTESYSTEM-ANBIETER", "🏦 POINTS SYSTEM PROVIDER", "🏦 PROVEEDOR DE PUNTOS", "🏦 FOURNISSEUR DE POINTS", "🏦 PROVEDOR DE PONTOS", "🏦 PUAN SİSTEMİ SAĞLAYICISI", "🏦 PUNTENSYSTEEM-PROVIDER", "🏦 DOSTAWCA SYSTEMU PUNKTÓW" },
        ["t2.configCard"] = new[] { "⚙️ ANBIETER-KONFIGURATION", "⚙️ PROVIDER CONFIGURATION", "⚙️ CONFIGURACIÓN DEL PROVEEDOR", "⚙️ CONFIGURATION DU FOURNISSEUR", "⚙️ CONFIGURAÇÃO DO PROVEDOR", "⚙️ SAĞLAYICI YAPILANDIRMASI", "⚙️ PROVIDER-CONFIGURATIE", "⚙️ KONFIGURACJA DOSTAWCY" },
        ["t2.testPts"] = new[] { "🔌 Punktesystem testen", "🔌 Test points system", "🔌 Probar sistema de puntos", "🔌 Tester le système de points", "🔌 Testar sistema de pontos", "🔌 Puan sistemini test et", "🔌 Puntensysteem testen", "🔌 Testuj system punktów" },

        ["t3.langLabel"] = new[] { "Sprache (heistLanguage):", "Language (heistLanguage):", "Idioma (heistLanguage):", "Langue (heistLanguage) :", "Idioma (heistLanguage):", "Dil (heistLanguage):", "Taal (heistLanguage):", "Język (heistLanguage):" },
        ["t3.loadTemplate"] = new[] { "📋 Vorlage übernehmen", "📋 Copy template to Custom", "📋 Copiar plantilla a Custom", "📋 Copier le modèle vers Custom", "📋 Copiar modelo para Custom", "📋 Şablonu Custom'a kopyala", "📋 Sjabloon kopiëren naar Custom", "📋 Kopiuj szablon do Custom" },
        ["t3.resetTexts"] = new[] { "↺ Custom-Texte leeren", "↺ Clear custom texts", "↺ Borrar textos personalizados", "↺ Effacer textes personnalisés", "↺ Limpar textos personalizados", "↺ Özel metinleri temizle", "↺ Eigen teksten wissen", "↺ Wyczyść własne teksty" },
        ["t3.msgListTitle"] = new[] { "📂 NACHRICHTEN-KEYS (30 TEXTE)", "📂 MESSAGE KEYS (30 TEXTS)", "📂 CLAVES DE MENSAJE (30 TEXTOS)", "📂 CLÉS DE MESSAGE (30 TEXTES)", "📂 CHAVES DE MENSAGEM (30 TEXTOS)", "📂 MESAJ ANAHTARLARI (30 METİN)", "📂 BERICHTSLEUTELS (30 TEKSTEN)", "📂 KLUCZE WIADOMOŚCI (30 TEKSTÓW)" },
        ["t3.placeholdersHint"] = new[] { "Klickbare Platzhalter (fügt an Cursor-Position ein):", "Clickable placeholders (inserts at cursor position):", "Marcadores clicables (inserta en la posición del cursor):", "Variables cliquables (insère à la position du curseur) :", "Marcadores clicáveis (insere na posição do cursor):", "Tıklanabilir yer tutucular (imleç konumuna ekler):", "Klikbare plaatshouders (voegt in bij cursor):", "Klikalne znaczniki (wstawia w miejscu kursora):" },

        ["t4.channelCard"] = new[] { "📡 UPDATE-KANAL & AUTOMATIK", "📡 UPDATE CHANNEL & AUTOMATION", "📡 CANAL DE ACTUALIZACIÓN Y AUTOMATIZACIÓN", "📡 CANAL DE MISE À JOUR & AUTOMATISATION", "📡 CANAL DE ATUALIZAÇÃO E AUTOMAÇÃO", "📡 GÜNCELLEME KANALI & OTOMASYON", "📡 UPDATEKANAAL & AUTOMATISERING", "📡 KANAŁ AKTUALIZACJI I AUTOMATYZACJA" },
        ["t4.stable"] = new[] { "📦 Stable (GitHub-Releases)", "📦 Stable (GitHub Releases)", "📦 Estable (GitHub Releases)", "📦 Stable (GitHub Releases)", "📦 Estável (GitHub Releases)", "📦 Kararlı (GitHub Sürümleri)", "📦 Stabiel (GitHub Releases)", "📦 Stabilny (Wydania GitHub)" },
        ["t4.stableDesc"] = new[] { "Stabile Releases von main.", "Stable releases from main.", "Versiones estables desde main.", "Versions stables depuis main.", "Versões estáveis da branch main.", "main dalından kararlı sürümler.", "Stabiele releases vanaf main.", "Stabilne wydania z gałęzi main." },
        ["t4.dev"] = new[] { "🧪 Dev / Beta (dev-Branch)", "🧪 Dev / Beta (dev branch)", "🧪 Dev / Beta (rama dev)", "🧪 Dev / Bêta (branche dev)", "🧪 Dev / Beta (branch dev)", "🧪 Dev / Beta (dev dalı)", "🧪 Dev / Bèta (dev-branch)", "🧪 Dev / Beta (gałąź dev)" },
        ["t4.devDesc"] = new[] { "Neueste Builds direkt vom dev-Branch.", "Latest builds directly from the dev branch.", "Últimas compilaciones directamente de la rama dev.", "Dernières versions directement depuis la branche dev.", "Builds mais recentes diretamente da branch dev.", "Doğrudan dev dalından en son derlemeler.", "Nieuwste builds direct van de dev-branch.", "Najnowsze kompilacje prosto z gałęzi dev." },
        ["t4.autoUpd"] = new[] { "Automatisch auf Updates prüfen (alle 24h)", "Automatically check for updates (every 24h)", "Buscar actualizaciones automáticamente (cada 24h)", "Vérifier les mises à jour automatiquement (24h)", "Verificar atualizações automaticamente (a cada 24h)", "Güncellemeleri otomatik kontrol et (her 24 saat)", "Automatisch controleren op updates (elke 24u)", "Automatycznie sprawdzaj aktualizacje (co 24h)" },
        ["t4.notifyChat"] = new[] { "Bei neuem Update im Twitch-Chat benachrichtigen", "Notify in Twitch chat when an update is available", "Notificar en el chat de Twitch si hay actualización", "Notifier dans le chat Twitch si mise à jour disponible", "Notificar no chat da Twitch quando houver atualização", "Yeni güncellemede Twitch sohbetinde bildir", "Melden in Twitch-chat bij nieuwe update", "Powiadamiaj na czacie Twitch o nowej aktualizacji" },
        ["t4.tokenCard"] = new[] { "🔑 GITHUB-TOKEN (OPTIONAL, DPAPI-VERSCHLÜSSELT)", "🔑 GITHUB TOKEN (OPTIONAL, DPAPI ENCRYPTED)", "🔑 TOKEN DE GITHUB (OPCIONAL, CIFRADO DPAPI)", "🔑 JETON GITHUB (OPTIONNEL, CHIFFRÉ DPAPI)", "🔑 TOKEN GITHUB (OPCIONAL, CRIPTOGRAFADO DPAPI)", "🔑 GITHUB TOKEN (İSTEĞE BAĞLI, DPAPI ŞİFRELİ)", "🔑 GITHUB-TOKEN (OPTIONEEL, DPAPI-VERSLEUTELD)", "🔑 TOKEN GITHUB (OPCJONALNY, SZYFROWANY DPAPI)" },
        ["t4.saveToken"] = new[] { "🔒 Token verschlüsselt speichern", "🔒 Save encrypted token", "🔒 Guardar token cifrado", "🔒 Enregistrer le jeton chiffré", "🔒 Salvar token criptografado", "🔒 Token'ı şifreli kaydet", "🔒 Token versleuteld opslaan", "🔒 Zapisz zaszyfrowany token" },
        ["t4.clearToken"] = new[] { "🗑️ Entfernen", "🗑️ Remove", "🗑️ Eliminar", "🗑️ Supprimer", "🗑️ Remover", "🗑️ Kaldır", "🗑️ Verwijderen", "🗑️ Usuń" },
        ["t4.ctrlCard"] = new[] { "🚀 UPDATE-STEUERUNG", "🚀 UPDATE CONTROLS", "🚀 CONTROL DE ACTUALIZACIONES", "🚀 CONTRÔLE DES MISES À JOUR", "🚀 CONTROLE DE ATUALIZAÇÕES", "🚀 GÜNCELLEME KONTROLÜ", "🚀 UPDATEBEHEER", "🚀 STEROWANIE AKTUALIZACJAMI" },
        ["t4.installedVer"] = new[] { "Installierte Version:", "Installed version:", "Versión instalada:", "Version installée :", "Versão instalada:", "Yüklü sürüm:", "Geïnstalleerde versie:", "Zainstalowana wersja:" },
        ["t4.checkUpd"] = new[] { "🔍 Jetzt auf Updates prüfen", "🔍 Check for updates now", "🔍 Buscar actualizaciones ahora", "🔍 Vérifier les mises à jour", "🔍 Verificar atualizações agora", "🔍 Şimdi güncellemeleri kontrol et", "🔍 Nu controleren op updates", "🔍 Sprawdź aktualizacje teraz" },
        ["t4.dlUpd"] = new[] { "⬇️ Update herunterladen (update.sb)", "⬇️ Download update (update.sb)", "⬇️ Descargar actualización (update.sb)", "⬇️ Télécharger la mise à jour (update.sb)", "⬇️ Baixar atualização (update.sb)", "⬇️ Güncellemeyi indir (update.sb)", "⬇️ Update downloaden (update.sb)", "⬇️ Pobierz aktualizację (update.sb)" },
        ["t4.rollback"] = new[] { "⏪ Rollback auf letztes Stable-Release", "⏪ Rollback to latest Stable release", "⏪ Volver a la última versión Stable", "⏪ Revenir à la dernière version Stable", "⏪ Reverter para a última versão Stable", "⏪ Son Kararlı sürüme geri dön", "⏪ Terugdraaien naar laatste Stable-release", "⏪ Przywróć ostatnie stabilne wydanie" },
        ["t4.openUpdDir"] = new[] { "📂 Update-Ordner öffnen", "📂 Open updates folder", "📂 Abrir carpeta de actualizaciones", "📂 Ouvrir le dossier des mises à jour", "📂 Abrir pasta de atualizações", "📂 Güncelleme klasörünü aç", "📂 Updatemap openen", "📂 Otwórz folder aktualizacji" },

        ["t5.liveCard"] = new[] { "📡 LIVE-STATUS & NOTFALL-STEUERUNG", "📡 LIVE STATUS & EMERGENCY CONTROLS", "📡 ESTADO EN VIVO Y CONTROL DE EMERGENCIA", "📡 STATUT EN DIRECT & CONTRÔLES D'URGENCE", "📡 STATUS AO VIVO E EMERGÊNCIA", "📡 CANLI DURUM & ACİL KONTROLLER", "📡 LIVE STATUS & NOODBEHEER", "📡 STATUS NA ŻYWO I AWARYJNE STEROWANIE" },
        ["t5.runSetup"] = new[] { "⚙️ Setup / Timer-Intervalle synchronisieren", "⚙️ Sync setup / timer intervals", "⚙️ Sincronizar configuración / temporizadores", "⚙️ Synchroniser la config / les minuteurs", "⚙️ Sincronizar setup / temporizadores", "⚙️ Kurulum / zamanlayıcıları eşitle", "⚙️ Setup / timer-intervallen synchroniseren", "⚙️ Synchronizuj konfigurację / timery" },
        ["t5.resetCd"] = new[] { "⏱️ Cooldown sofort zurücksetzen", "⏱️ Reset cooldown immediately", "⏱️ Reiniciar cooldown ahora", "⏱️ Réinitialiser le cooldown", "⏱️ Zerar cooldown agora", "⏱️ Bekleme süresini hemen sıfırla", "⏱️ Cooldown direct resetten", "⏱️ Zresetuj cooldown natychmiast" },
        ["t5.abortLobby"] = new[] { "🛑 Laufende Lobby abbrechen & Einsätze erstatten", "🛑 Abort active lobby & refund bets", "🛑 Cancelar lobby activa y reembolsar apuestas", "🛑 Annuler le lobby actif et rembourser", "🛑 Cancelar lobby ativa e reembolsar apostas", "🛑 Aktif lobiyi iptal et ve bahisleri iade et", "🛑 Actieve lobby annuleren & inzetten terugbetalen", "🛑 Przerwij aktywne lobby i zwróć stawki" },
        ["t5.diagCard"] = new[] { "🛠️ DIAGNOSE, DEBUG & ABLAGE", "🛠️ DIAGNOSTICS, DEBUG & STORAGE", "🛠️ DIAGNÓSTICO, DEPURACIÓN Y ALMACENAMIENTO", "🛠️ DIAGNOSTIC, DÉBOGAGE & STOCKAGE", "🛠️ DIAGNÓSTICO, DEPURAÇÃO E ARMAZENAMENTO", "🛠️ TANILAMA, HATA AYIKLAMA & DEPOLAMA", "🛠️ DIAGNOSE, DEBUG & OPSLAG", "🛠️ DIAGNOSTYKA, DEBUG I PLIKI" },
        ["t5.debugChk"] = new[] { "Erweitertes Debug-Logging im Streamer.bot-Log aktivieren", "Enable extended debug logging in Streamer.bot log", "Activar registro de depuración extendido en Streamer.bot", "Activer la journalisation de débogage étendue dans Streamer.bot", "Ativar log de depuração estendido no Streamer.bot", "Streamer.bot günlüğünde gelişmiş hata ayıklamayı etkinleştir", "Uitgebreide debug-logging in Streamer.bot-log inschakelen", "Włącz rozszerzone logowanie debugowania w Streamer.bot" },
        ["t5.openPluginDir"] = new[] { "📂 Plugin-Ordner", "📂 Plugin folder", "📂 Carpeta del plugin", "📂 Dossier du plugin", "📂 Pasta do plugin", "📂 Eklenti klasörü", "📂 Pluginmap", "📂 Folder wtyczki" },
        ["t5.openDataDir"] = new[] { "📁 Data-Ordner", "📁 Data folder", "📁 Carpeta Data", "📁 Dossier Data", "📁 Pasta Data", "📁 Veri klasörü", "📁 Datamap", "📁 Folder Data" },
        ["t5.openBackupsDir"] = new[] { "🗂️ Backups-Ordner", "🗂️ Backups folder", "🗂️ Carpeta Backups", "🗂️ Dossier Backups", "🗂️ Pasta Backups", "🗂️ Yedekler klasörü", "🗂️ Back-upmap", "🗂️ Folder kopii" },
        ["t5.migrateLegacy"] = new[] { "📋 Legacy-Migration", "📋 Legacy migration", "📋 Migración Legacy", "📋 Migration Legacy", "📋 Migração Legacy", "📋 Eski veri aktarımı", "📋 Legacy-migratie", "📋 Migracja Legacy" },

        ["t6.title"] = new[] { "📜 LETZTE FIXES & ÄNDERUNGEN (GITHUB)", "📜 RECENT FIXES & CHANGES (GITHUB)", "📜 ÚLTIMOS CAMBIOS Y CORRECCIONES (GITHUB)", "📜 DERNIERS CORRECTIFS & CHANGEMENTS (GITHUB)", "📜 CORREÇÕES E ALTERAÇÕES RECENTES (GITHUB)", "📜 SON DÜZELTMELER VE DEĞİŞİKLİKLER (GITHUB)", "📜 RECENTE FIXES & WIJZIGINGEN (GITHUB)", "📜 OSTATNIE POPRAWKI I ZMIANY (GITHUB)" },
        ["t6.devCommits"] = new[] { "🧪 Dev-Commits", "🧪 Dev Commits", "🧪 Commits Dev", "🧪 Commits Dev", "🧪 Commits Dev", "🧪 Dev Commit'leri", "🧪 Dev-commits", "🧪 Commity Dev" },
        ["t6.releases"] = new[] { "📦 Releases", "📦 Releases", "📦 Lanzamientos", "📦 Versions", "📦 Releases", "📦 Sürümler", "📦 Releases", "📦 Wydania" },
        ["t6.refresh"] = new[] { "🔄 Aktualisieren", "🔄 Refresh", "🔄 Actualizar", "🔄 Actualiser", "🔄 Atualizar", "🔄 Yenile", "🔄 Vernieuwen", "🔄 Odśwież" },
        ["t6.openGithub"] = new[] { "🌐 Auf GitHub öffnen", "🌐 Open on GitHub", "🌐 Abrir en GitHub", "🌐 Ouvrir sur GitHub", "🌐 Abrir no GitHub", "🌐 GitHub'da aç", "🌐 Openen op GitHub", "🌐 Otwórz na GitHub" },

        ["status.saved"] = new[] { "Gespeichert (+ Backup erstellt)  •  {0}", "Saved (+ backup created)  •  {0}", "Guardado (+ copia creada)  •  {0}", "Enregistré (+ sauvegarde)  •  {0}", "Salvo (+ backup criado)  •  {0}", "Kaydedildi (+ yedek oluşturuldu)  •  {0}", "Opgeslagen (+ back-up gemaakt)  •  {0}", "Zapisano (+ kopia utworzona)  •  {0}" },
        ["status.defaultsLoaded"] = new[] { "Standardwerte geladen — zum Übernehmen auf 'Speichern' klicken.", "Defaults loaded — click 'Save' to apply.", "Valores predeterminados cargados — pulsa 'Guardar' para aplicar.", "Valeurs par défaut chargées — cliquez sur 'Enregistrer'.", "Padrões carregados — clique em 'Salvar' para aplicar.", "Varsayılanlar yüklendi — uygulamak için 'Kaydet' tıklayın.", "Standaardwaarden geladen — klik op 'Opslaan' om toe te passen.", "Załadowano domyślne — kliknij 'Zapisz', aby zastosować." },
        ["status.templateCopied"] = new[] { "Vorlage aus '{0}' in Custom-Texte übernommen.", "Template from '{0}' copied to custom texts.", "Plantilla de '{0}' copiada a textos personalizados.", "Modèle de '{0}' copié dans les textes personnalisés.", "Modelo de '{0}' copiado para textos personalizados.", "'{0}' şablonu özel metinlere kopyalandı.", "Sjabloon uit '{0}' gekopieerd naar eigen teksten.", "Szablon z '{0}' skopiowany do własnych tekstów." },
        ["status.textsReset"] = new[] { "Custom-Texte geleert (Standard-Sprachtexte aktiv).", "Custom texts cleared (built-in language texts active).", "Textos personalizados borrados (textos predeterminados activos).", "Textes personnalisés effacés (textes par défaut actifs).", "Textos personalizados limpos (textos padrão ativos).", "Özel metinler temizlendi (varsayılan metinler aktif).", "Eigen teksten gewist (standaardteksten actief).", "Własne teksty wyczyszczone (aktywne domyślne teksty)." },
        ["dialog.defaultsTitle"] = new[] { "Standardwerte", "Defaults", "Valores predeterminados", "Valeurs par défaut", "Padrões", "Varsayılanlar", "Standaardwaarden", "Domyślne" },
        ["dialog.defaultsPrompt"] = new[] { "Alle Einstellungen auf Standardwerte zurücksetzen? (Wird erst mit 'Speichern' übernommen)", "Reset all settings to defaults? (Applied only after clicking 'Save')", "¿Restablecer todos los ajustes a valores predeterminados? (Se aplica al guardar)", "Réinitialiser tous les paramètres par défaut ? (Appliqué après enregistrement)", "Redefinir todas as configurações para os padrões? (Aplicado ao salvar)", "Tüm ayarlar varsayılanlara sıfırlansın mı? (Kaydedilince uygulanır)", "Alle instellingen terugzetten naar standaardwaarden? (Pas actief na opslaan)", "Przywrócić wszystkie ustawienia do domyślnych? (Zastosowane po zapisaniu)" },
        ["dialog.saveErrorTitle"] = new[] { "Speicherfehler", "Save Error", "Error al guardar", "Erreur d'enregistrement", "Erro ao salvar", "Kaydetme Hatası", "Opslagfout", "Błąd zapisu" },
        ["dialog.saveErrorMsg"] = new[] { "Fehler beim Speichern von settings.json. Details im Streamer.bot-Log.", "Failed to save settings.json. See Streamer.bot log for details.", "Error al guardar settings.json. Ver detalles en el registro de Streamer.bot.", "Échec de l'enregistrement de settings.json. Voir le journal Streamer.bot.", "Erro ao salvar settings.json. Veja detalhes no log do Streamer.bot.", "settings.json kaydedilemedi. Ayrıntılar Streamer.bot günlüğünde.", "Opslaan van settings.json mislukt. Zie Streamer.bot-log voor details.", "Błąd zapisu settings.json. Szczegóły w logu Streamer.bot." }
    };

    private string UiText(string key, string guiLang)
    {
        string[] arr;
        if (GuiTexts.TryGetValue(key, out arr) && arr != null && arr.Length >= 8)
        {
            int idx = GetGuiLangIndex(guiLang);
            if (idx >= 0 && idx < arr.Length && !string.IsNullOrEmpty(arr[idx])) return arr[idx];
            if (!string.IsNullOrEmpty(arr[1])) return arr[1];
        }
        return key;
    }

    private string UiTextFmt(string key, string guiLang, params object[] fmtArgs)
    {
        string tpl = UiText(key, guiLang);
        try { return string.Format(CultureInfo.InvariantCulture, tpl, fmtArgs); }
        catch { return tpl; }
    }

    private void ApplyGuiLanguageToTree(DependencyObject root, string guiLang)
    {
        if (root == null) return;
        FrameworkElement fe = root as FrameworkElement;
        if (fe != null && fe.Tag is string)
        {
            string tag = (string)fe.Tag;
            string[] parts = tag.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.StartsWith("i18n:", StringComparison.OrdinalIgnoreCase))
                {
                    string key = part.Substring(5).Trim();
                    string val = UiText(key, guiLang);
                    TextBlock tb = fe as TextBlock;
                    if (tb != null) tb.Text = val;
                    else
                    {
                        ContentControl cc = fe as ContentControl;
                        if (cc != null) cc.Content = val;
                    }
                }
                else if (part.StartsWith("tip:", StringComparison.OrdinalIgnoreCase))
                {
                    string tipKey = part.Substring(4).Trim();
                    fe.ToolTip = UiText(tipKey, guiLang);
                }
            }
        }
        try
        {
            foreach (object child in LogicalTreeHelper.GetChildren(root))
            {
                DependencyObject depChild = child as DependencyObject;
                if (depChild != null) ApplyGuiLanguageToTree(depChild, guiLang);
            }
        }
        catch { }
    }

    private string GetStoredLanguageFast()
    {
        BankheistSettings settings = GetLoadedSettings();
        if (settings != null && !string.IsNullOrWhiteSpace(settings.Language))
            return NormalizeLanguage(settings.Language);

        string globalLang = GetGlobalStringRaw(VarLanguage);
        if (string.IsNullOrEmpty(globalLang))
            globalLang = GetGlobalStringRaw("heistLanguage");
        return !string.IsNullOrWhiteSpace(globalLang) ? NormalizeLanguage(globalLang) : DetectSystemLanguage();
    }

    private string NormalizeLanguage(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return DetectSystemLanguage();

        string s = raw.Trim().ToLowerInvariant().Replace("_", "-");
        switch (s)
        {
            case "custom":
            case "eigen":
            case "benutzerdefiniert":
                return "custom";
            case "de":
            case "german":
            case "deutsch":
            case "deu":
                return "de";
            case "en":
            case "english":
            case "eng":
                return "en";
            case "es":
            case "spanish":
            case "espanol":
            case "español":
            case "esp":
                return "es";
            case "fr":
            case "french":
            case "francais":
            case "français":
            case "fra":
                return "fr";
            case "pt":
            case "ptbr":
            case "pt-br":
            case "portuguese":
            case "portugues":
            case "português":
            case "por":
                return "pt-br";
            case "tr":
            case "turkish":
            case "turkce":
            case "türkçe":
            case "tur":
                return "tr";
            case "nl":
            case "dutch":
            case "nederlands":
            case "nld":
                return "nl";
            case "pl":
            case "polish":
            case "polski":
            case "pol":
                return "pl";
            default:
                return "en";
        }
    }

    private string Msg(string key, string lang)
    {
        lang = NormalizeLanguage(lang);

        // Always allow heistWordPoints (e.g., "Rupees") to override the currency label in all modes
        if (key == "heistWordPoints")
        {
            string customWord = GetOptionalConfigString("heistWordPoints");
            if (!string.IsNullOrEmpty(customWord))
                return customWord;

            string fallbackLang = lang == "custom" ? "en" : lang;
            string builtInWord = GetBuiltInMessage("heistWordPoints", fallbackLang);
            return !string.IsNullOrEmpty(builtInWord) ? builtInWord : "points";
        }

        string template;

        // Native custom mode
        if (lang == "custom")
        {
            string customMsg = GetOptionalConfigString(key);
            if (!string.IsNullOrEmpty(customMsg))
            {
                template = customMsg;
            }
            else
            {
                string customMsgSuffix = GetOptionalConfigString(key + "_custom");
                if (!string.IsNullOrEmpty(customMsgSuffix))
                {
                    template = customMsgSuffix;
                }
                else
                {
                    string builtInFallback = GetBuiltInMessage(key, "en");
                    template = !string.IsNullOrEmpty(builtInFallback)
                        ? builtInFallback
                        : GetBuiltInMessage(key, "de");
                }
            }
        }
        else
        {
            // Built-in mode (de, en, es, fr, pt-br, tr, nl, pl)
            string builtIn = GetBuiltInMessage(key, lang);
            if (!string.IsNullOrEmpty(builtIn))
            {
                template = builtIn;
            }
            else
            {
                string english = GetBuiltInMessage(key, "en");
                template = !string.IsNullOrEmpty(english) ? english : key;
            }
        }

        return ApplyPointsWord(template, lang);
    }

    private string ApplyPointsWord(string template, string lang)
    {
        if (string.IsNullOrEmpty(template) || template.IndexOf("%pointsWord", StringComparison.Ordinal) < 0)
            return template;

        string customWord = GetOptionalConfigString("heistWordPoints");
        string effectiveLang = lang == "custom" ? "de" : lang;
        string defaultWord = GetBuiltInMessage("heistWordPoints", effectiveLang);
        if (string.IsNullOrEmpty(defaultWord))
            defaultWord = "points";

        string word = !string.IsNullOrEmpty(customWord) ? customWord : defaultWord;
        string wordDativeDe = !string.IsNullOrEmpty(customWord) ? customWord : "Punkten";
        string wordGenitivePl = !string.IsNullOrEmpty(customWord) ? customWord : "punktów";
        string wordPossessiveTr = !string.IsNullOrEmpty(customWord) ? customWord : "puanın";

        return template
            .Replace("%pointsWordDative%", wordDativeDe)
            .Replace("%pointsWordGenitive%", wordGenitivePl)
            .Replace("%pointsWordTrPossessive%", wordPossessiveTr)
            .Replace("%pointsWord%", word);
    }

    private string GetBuiltInMessage(string key, string lang)
    {
        switch (NormalizeLanguage(lang))
        {
            case "de":
                return GetBuiltInDe(key);
            case "en":
                return GetBuiltInEn(key);
            case "es":
                return GetBuiltInEs(key);
            case "fr":
                return GetBuiltInFr(key);
            case "pt-br":
                return GetBuiltInPtBr(key);
            case "tr":
                return GetBuiltInTr(key);
            case "nl":
                return GetBuiltInNl(key);
            case "pl":
                return GetBuiltInPl(key);
            default:
                return GetBuiltInEn(key);
        }
    }


    private string GetBuiltInDe(string key)
    {
        switch (key)
        {
            case "heistMsgSetupStarted":
                return "⚙️ Starte automatisches Heist-System Setup...";
            case "heistMsgSetupCompleted":
                return "✅ Setup abgeschlossen! Sprache und Punktesystem-Einstellungen wurden gespeichert.";
            case "heistMsgSetupDenied":
                return "❌ %user% Du hast keine Berechtigung, das Setup für %command% auszuführen! (Nur Moderatoren/Broadcaster)";
            case "heistMsgStart":
                return "🚨 BANKRAUB! %user% plant einen Raubzug! Tippe %command% <einsatz> um mitzumachen! Ihr habt %remainingTime% Sekunden Zeit!";
            case "heistMsgJoined":
                return "✅ %user% ist dem Raubzug mit %amount% %pointsWordDative% beigetreten!";
            case "heistMsgReminder":
                return "⏰ ACHTUNG: Der Raubzug kann wieder starten! Tippe %command% <einsatz> (%min% - %max%) zum Beitreten!";
            case "heistMsgNotEnoughPoints":
                return "❌ %user%, du hast nicht genügend %pointsWord%! Du besitzt: %currentPoints%.";
            case "heistMsgInvalidBet":
                return "❌ Ungültiger Einsatz! Der Einsatz muss zwischen %min% und %max% %pointsWordDative% liegen (oder 'all').";
            case "heistMsgCooldown":
                return "⏳ Die Bank ist nach dem letzten Überfall noch auf der Hut! Warte noch %cooldown% Sekunden.";
            case "heistMsgAlreadyIn":
                return "⚠️ %user%, du bist bereits beim Raubzug dabei!";
            case "heistMsgNotEnoughPlayers":
                return "❌ Der Raubzug wurde abgebrochen. Es wurden mindestens %minPlayers% Teilnehmer benötigt.";
            case "heistMsgProgress":
                return "💰 Die Crew ist in die Bank eingedrungen! Die Alarmanlage schlägt an...";
            case "heistMsgGetaway":
                return "🚓 Die Beute ist im Sack! Die Crew tritt die Flucht vor der Polizei an...";
            case "heistMsgSuccess":
                return "🏆 DER RAUB WAR ERFOLGREICH! Entkommen: %survivors%. Gefasst: %caught%. Gesamtbeute: %payout% %pointsWord%!";
            case "heistMsgPartial":
                return "⚠️ DER RAUB WAR NUR TEILERFOLGREICH! Entkommen: %survivors%. Gefasst: %caught%. Erbeutete %pointsWord%: %payout%!";
            case "heistMsgFailed":
                return "💀 DER RAUB IST KOMPLETT GESCHEITERT! Die Polizeieinheiten haben alle Räuber (%caught%) gefasst! Die Bank bleibt gesichert.";
            case "heistMsgStatusActive":
                return "🔍 STATUS: Raubzug läuft! Verbleibende Beitrittszeit: %remainingTime%s | Dein Einsatz: %userBet% | Gesamtpott: %totalBet% %pointsWord% (%players% Räuber)";
            case "heistMsgStatusCooldown":
                return "⏳ STATUS: Aktuell läuft kein Raub. Die Bank ist noch %cooldown% Sekunden lang gesperrt.";
            case "heistMsgStatusIdle":
                return "ℹ️ Aktuell ist kein Raubzug aktiv. Starte einen mit %command% <einsatz> (%min% - %max% %pointsWord%)!";
            case "heistMsgNobodySurvivors":
                return "Niemand";
            case "heistMsgNobodyCaught":
                return "Niemand";
            case "heistMsgPointsApiError":
                return "❌ Das Punktesystem ist gerade nicht erreichbar oder nicht korrekt eingerichtet. Bitte später erneut versuchen.";
            case "heistMsgStatusNotJoined":
                return "Nicht dabei";
            case "heistMsgUpdateAvailable":
                return "🔔 Bankheist-Update verfügbar! Aktuell: v%currentVersion% → Neu: v%latestVersion% | %url%";
            case "heistMsgUpdateUpToDate":
                return "✅ Bankheist ist auf dem neuesten Stand (v%currentVersion%).";
            case "heistMsgUpdateCheckFailed":
                return "⚠️ Update-Prüfung fehlgeschlagen (aktuell: v%currentVersion%). Details im Streamer.bot-Log.";
            case "heistMsgUpdateDenied":
                return "❌ %user%, nur der Broadcaster darf den Update-Check ausführen!";
            case "heistMsgUpdateDownloadSuccess":
                return "📦 Update v%latestVersion% gespeichert (%filePath%) & in die Zwischenablage kopiert! In Streamer.bot: Import → Strg+V → Import.";
            case "heistMsgUpdateDownloadFileOnly":
                return "📦 Update v%latestVersion% gespeichert unter: %filePath% (Inhalt kopieren → Streamer.bot → Import).";
            case "heistMsgUpdateDownloadFailed":
                return "❌ Download von Update v%latestVersion% fehlgeschlagen. Details im Streamer.bot-Log.";
            case "heistMsgUpdateDownloadDenied":
                return "❌ %user%, nur der Broadcaster darf das Update herunterladen!";
            case "heistWordPoints":
                return "Punkte";
            default:
                return "";
        }
    }

    private string GetBuiltInEn(string key)
    {
        switch (key)
        {
            case "heistMsgSetupStarted":
                return "⚙️ Starting automatic heist system setup...";
            case "heistMsgSetupCompleted":
                return "✅ Setup complete! Language and points-system settings have been saved.";
            case "heistMsgSetupDenied":
                return "❌ %user%, you are not allowed to run setup for %command%! (Moderators/Broadcaster only)";
            case "heistMsgStart":
                return "🚨 BANK HEIST! %user% is planning a robbery! Type %command% <bet> to join! You have %remainingTime% seconds!";
            case "heistMsgJoined":
                return "✅ %user% joined the heist with %amount% %pointsWord%!";
            case "heistMsgReminder":
                return "⏰ The bank can be robbed again! Type %command% <bet> (%min% - %max%) to join!";
            case "heistMsgNotEnoughPoints":
                return "❌ %user%, you don't have enough %pointsWord%! You currently have: %currentPoints%.";
            case "heistMsgInvalidBet":
                return "❌ Invalid bet! Your bet must be between %min% and %max% %pointsWord% (or 'all').";
            case "heistMsgCooldown":
                return "⏳ The bank is still on guard after the last heist! Wait %cooldown% more seconds.";
            case "heistMsgAlreadyIn":
                return "⚠️ %user%, you are already in the heist!";
            case "heistMsgNotEnoughPlayers":
                return "❌ The heist was cancelled. At least %minPlayers% participant(s) were required.";
            case "heistMsgProgress":
                return "💰 The crew has entered the bank! The alarm is going off...";
            case "heistMsgGetaway":
                return "🚓 The loot is bagged! The crew is making their getaway from the police...";
            case "heistMsgSuccess":
                return "🏆 THE HEIST WAS SUCCESSFUL! Escaped: %survivors%. Caught: %caught%. Total loot: %payout% %pointsWord%!";
            case "heistMsgPartial":
                return "⚠️ THE HEIST WAS ONLY PARTLY SUCCESSFUL! Escaped: %survivors%. Caught: %caught%. Looted %pointsWord%: %payout%!";
            case "heistMsgFailed":
                return "💀 THE HEIST FAILED COMPLETELY! The police caught every robber (%caught%)! The bank stays secure.";
            case "heistMsgStatusActive":
                return "🔍 STATUS: Heist in progress! Join time left: %remainingTime%s | Your bet: %userBet% | Total pot: %totalBet% %pointsWord% (%players% robbers)";
            case "heistMsgStatusCooldown":
                return "⏳ STATUS: No heist is running. The bank is locked down for %cooldown% more seconds.";
            case "heistMsgStatusIdle":
                return "ℹ️ No heist is active right now. Start one with %command% <bet> (%min% - %max% %pointsWord%)!";
            case "heistMsgNobodySurvivors":
                return "Nobody";
            case "heistMsgNobodyCaught":
                return "Nobody";
            case "heistMsgPointsApiError":
                return "❌ The points service is not available or is not configured correctly. Please try again later.";
            case "heistMsgStatusNotJoined":
                return "Not joined";
            case "heistMsgUpdateAvailable":
                return "🔔 Bankheist update available! Current: v%currentVersion% → Latest: v%latestVersion% | %url%";
            case "heistMsgUpdateUpToDate":
                return "✅ Bankheist is up to date (v%currentVersion%).";
            case "heistMsgUpdateCheckFailed":
                return "⚠️ Update check failed (current: v%currentVersion%). Check the Streamer.bot log for details.";
            case "heistMsgUpdateDenied":
                return "❌ %user%, only the broadcaster is allowed to run the update check!";
            case "heistMsgUpdateDownloadSuccess":
                return "📦 Update v%latestVersion% saved (%filePath%) & copied to clipboard! In Streamer.bot: Import → Ctrl+V → Import.";
            case "heistMsgUpdateDownloadFileOnly":
                return "📦 Update v%latestVersion% saved to: %filePath% (copy contents → Streamer.bot → Import).";
            case "heistMsgUpdateDownloadFailed":
                return "❌ Failed to download update v%latestVersion%. Check the Streamer.bot log for details.";
            case "heistMsgUpdateDownloadDenied":
                return "❌ %user%, only the broadcaster is allowed to download updates!";
            case "heistWordPoints":
                return "points";
            default:
                return "";
        }
    }

    private string GetBuiltInEs(string key)
    {
        switch (key)
        {
            case "heistMsgSetupStarted":
                return "⚙️ Iniciando la configuración automática del sistema de atracos...";
            case "heistMsgSetupCompleted":
                return "✅ Configuración completada. Se guardaron el idioma y el sistema de puntos.";
            case "heistMsgSetupDenied":
                return "❌ %user%, no tienes permiso para ejecutar la configuración de %command%. (Solo moderadores/broadcaster)";
            case "heistMsgStart":
                return "🚨 ¡ATRACO AL BANCO! %user% está planeando un golpe. Escribe %command% <apuesta> para unirte. ¡Tienes %remainingTime% segundos!";
            case "heistMsgJoined":
                return "✅ %user% se unió al atraco con %amount% %pointsWord%.";
            case "heistMsgReminder":
                return "⏰ ¡El banco puede volver a ser atracado! Escribe %command% <apuesta> (%min% - %max%) para unirte.";
            case "heistMsgNotEnoughPoints":
                return "❌ %user%, no tienes suficientes %pointsWord%. Tienes: %currentPoints%.";
            case "heistMsgInvalidBet":
                return "❌ Apuesta no válida. Debe estar entre %min% y %max% %pointsWord% (o 'all').";
            case "heistMsgCooldown":
                return "⏳ ¡El banco sigue en alerta tras el último atraco! Espera %cooldown% segundos más.";
            case "heistMsgAlreadyIn":
                return "⚠️ %user%, ya estás dentro del atraco.";
            case "heistMsgNotEnoughPlayers":
                return "❌ El atraco fue cancelado. Se necesitaban al menos %minPlayers% participante(s).";
            case "heistMsgProgress":
                return "💰 ¡La banda entró al banco! La alarma está sonando...";
            case "heistMsgGetaway":
                return "🚓 ¡El botín está asegurado! ¡La banda huye de la policía...";
            case "heistMsgSuccess":
                return "🏆 ¡EL ATRACO FUE UN ÉXITO! Escaparon: %survivors%. Capturados: %caught%. Botín total: %payout% %pointsWord%.";
            case "heistMsgPartial":
                return "⚠️ ¡EL ATRACO FUE PARCIALMENTE EXITOSO! Escaparon: %survivors%. Capturados: %caught%. Botín robado: %payout% %pointsWord%.";
            case "heistMsgFailed":
                return "💀 ¡EL ATRACO FRACASÓ POR COMPLETO! La policía atrapó a todos los ladrones (%caught%). El banco sigue protegido.";
            case "heistMsgStatusActive":
                return "🔍 ESTADO: ¡Atraco en curso! Tiempo para unirse: %remainingTime%s | Tu apuesta: %userBet% | Bote total: %totalBet% %pointsWord% (%players% ladrones)";
            case "heistMsgStatusCooldown":
                return "⏳ ESTADO: No hay ningún atraco activo. El banco seguirá bloqueado durante %cooldown% segundos.";
            case "heistMsgStatusIdle":
                return "ℹ️ No hay ningún atraco activo. Inicia uno con %command% <apuesta> (%min% - %max% %pointsWord%).";
            case "heistMsgNobodySurvivors":
                return "Nadie";
            case "heistMsgNobodyCaught":
                return "Nadie";
            case "heistMsgPointsApiError":
                return "❌ El servicio de puntos no está disponible o no está configurado correctamente. Inténtalo más tarde.";
            case "heistMsgStatusNotJoined":
                return "No unido";
            case "heistMsgUpdateAvailable":
                return "🔔 ¡Actualización de Bankheist disponible! Actual: v%currentVersion% → Nueva: v%latestVersion% | %url%";
            case "heistMsgUpdateUpToDate":
                return "✅ Bankheist está actualizado (v%currentVersion%).";
            case "heistMsgUpdateCheckFailed":
                return "⚠️ Error al comprobar actualizaciones (actual: v%currentVersion%). Revisa el registro de Streamer.bot.";
            case "heistMsgUpdateDenied":
                return "❌ %user%, ¡solo el broadcaster puede comprobar actualizaciones!";
            case "heistMsgUpdateDownloadSuccess":
                return "📦 Actualización v%latestVersion% guardada (%filePath%) y copiada al portapapeles. En Streamer.bot: Import → Ctrl+V → Import.";
            case "heistMsgUpdateDownloadFileOnly":
                return "📦 Actualización v%latestVersion% guardada en: %filePath% (copia el contenido → Streamer.bot → Import).";
            case "heistMsgUpdateDownloadFailed":
                return "❌ Error al descargar la actualización v%latestVersion%. Revisa el registro de Streamer.bot.";
            case "heistMsgUpdateDownloadDenied":
                return "❌ %user%, ¡solo el broadcaster puede descargar actualizaciones!";
            case "heistWordPoints":
                return "puntos";
            default:
                return "";
        }
    }

    private string GetBuiltInFr(string key)
    {
        switch (key)
        {
            case "heistMsgSetupStarted":
                return "⚙️ Lancement de la configuration automatique du système de braquage...";
            case "heistMsgSetupCompleted":
                return "✅ Configuration terminée ! La langue et le système de points ont été enregistrés.";
            case "heistMsgSetupDenied":
                return "❌ %user%, tu n'as pas l'autorisation de lancer la configuration de %command% ! (Modérateurs/Broadcaster uniquement)";
            case "heistMsgStart":
                return "🚨 BRAQUAGE DE BANQUE ! %user% prépare un coup ! Tape %command% <mise> pour participer ! Vous avez %remainingTime% secondes !";
            case "heistMsgJoined":
                return "✅ %user% rejoint le braquage avec %amount% %pointsWord% !";
            case "heistMsgReminder":
                return "⏰ La banque peut être braquée à nouveau ! Tape %command% <mise> (%min% - %max%) pour participer !";
            case "heistMsgNotEnoughPoints":
                return "❌ %user%, tu n'as pas assez de %pointsWord% ! Tu as actuellement : %currentPoints%.";
            case "heistMsgInvalidBet":
                return "❌ Mise invalide ! Elle doit être comprise entre %min% et %max% %pointsWord% (ou 'all').";
            case "heistMsgCooldown":
                return "⏳ La banque est encore sur ses gardes après le dernier braquage ! Attends encore %cooldown% secondes.";
            case "heistMsgAlreadyIn":
                return "⚠️ %user%, tu participes déjà au braquage !";
            case "heistMsgNotEnoughPlayers":
                return "❌ Le braquage a été annulé. Il fallait au moins %minPlayers% participant(s).";
            case "heistMsgProgress":
                return "💰 L'équipe est entrée dans la banque ! L'alarme se déclenche...";
            case "heistMsgGetaway":
                return "🚓 Le butin est dans le sac ! L'équipe prend la fuite devant la police...";
            case "heistMsgSuccess":
                return "🏆 LE BRAQUAGE EST UNE RÉUSSITE ! Évadés : %survivors%. Arrêtés : %caught%. Butin total : %payout% %pointsWord% !";
            case "heistMsgPartial":
                return "⚠️ LE BRAQUAGE N'A RÉUSSI QU'EN PARTIE ! Évadés : %survivors%. Arrêtés : %caught%. Butin volé : %payout% %pointsWord% !";
            case "heistMsgFailed":
                return "💀 LE BRAQUAGE A COMPLÈTEMENT ÉCHOUÉ ! La police a arrêté tous les braqueurs (%caught%) ! La banque reste sécurisée.";
            case "heistMsgStatusActive":
                return "🔍 STATUT : Braquage en cours ! Temps restant pour rejoindre : %remainingTime%s | Ta mise : %userBet% | Pot total : %totalBet% %pointsWord% (%players% braqueurs)";
            case "heistMsgStatusCooldown":
                return "⏳ STATUT : Aucun braquage en cours. La banque est verrouillée encore %cooldown% secondes.";
            case "heistMsgStatusIdle":
                return "ℹ️ Aucun braquage actif pour le moment. Lance-en un avec %command% <mise> (%min% - %max% %pointsWord%) !";
            case "heistMsgNobodySurvivors":
                return "Personne";
            case "heistMsgNobodyCaught":
                return "Personne";
            case "heistMsgPointsApiError":
                return "❌ Le service de points n'est pas disponible ou n'est pas configuré correctement. Réessaie plus tard.";
            case "heistMsgStatusNotJoined":
                return "Pas inscrit";
            case "heistMsgUpdateAvailable":
                return "🔔 Mise à jour Bankheist disponible ! Actuelle : v%currentVersion% → Nouvelle : v%latestVersion% | %url%";
            case "heistMsgUpdateUpToDate":
                return "✅ Bankheist est à jour (v%currentVersion%).";
            case "heistMsgUpdateCheckFailed":
                return "⚠️ Échec de la vérification de mise à jour (actuelle : v%currentVersion%). Voir les logs Streamer.bot.";
            case "heistMsgUpdateDenied":
                return "❌ %user%, seul le broadcaster peut vérifier les mises à jour !";
            case "heistMsgUpdateDownloadSuccess":
                return "📦 Mise à jour v%latestVersion% enregistrée (%filePath%) et copiée dans le presse-papiers ! Dans Streamer.bot : Import → Ctrl+V → Import.";
            case "heistMsgUpdateDownloadFileOnly":
                return "📦 Mise à jour v%latestVersion% enregistrée dans : %filePath% (copie le contenu → Streamer.bot → Import).";
            case "heistMsgUpdateDownloadFailed":
                return "❌ Échec du téléchargement de la mise à jour v%latestVersion%. Voir les logs Streamer.bot.";
            case "heistMsgUpdateDownloadDenied":
                return "❌ %user%, seul le broadcaster peut télécharger les mises à jour !";
            case "heistWordPoints":
                return "points";
            default:
                return "";
        }
    }

    private string GetBuiltInPtBr(string key)
    {
        switch (key)
        {
            case "heistMsgSetupStarted":
                return "⚙️ Iniciando a configuração automática do sistema de assalto...";
            case "heistMsgSetupCompleted":
                return "✅ Configuração concluída! Idioma e sistema de pontos foram salvos.";
            case "heistMsgSetupDenied":
                return "❌ %user%, você não tem permissão para executar a configuração de %command%! (Somente moderadores/broadcaster)";
            case "heistMsgStart":
                return "🚨 ASSALTO AO BANCO! %user% está planejando um roubo! Digite %command% <aposta> para participar! Vocês têm %remainingTime% segundos!";
            case "heistMsgJoined":
                return "✅ %user% entrou no assalto com %amount% %pointsWord%!";
            case "heistMsgReminder":
                return "⏰ O banco já pode ser assaltado de novo! Digite %command% <aposta> (%min% - %max%) para participar!";
            case "heistMsgNotEnoughPoints":
                return "❌ %user%, você não tem %pointsWord% suficientes! Você tem: %currentPoints%.";
            case "heistMsgInvalidBet":
                return "❌ Aposta inválida! A aposta deve ficar entre %min% e %max% %pointsWord% (ou 'all').";
            case "heistMsgCooldown":
                return "⏳ O banco ainda está em alerta depois do último assalto! Aguarde mais %cooldown% segundos.";
            case "heistMsgAlreadyIn":
                return "⚠️ %user%, você já está participando do assalto!";
            case "heistMsgNotEnoughPlayers":
                return "❌ O assalto foi cancelado. Eram necessários pelo menos %minPlayers% participante(s).";
            case "heistMsgProgress":
                return "💰 A equipe entrou no banco! O alarme disparou...";
            case "heistMsgGetaway":
                return "🚓 O dinheiro está na mala! A equipe está fugindo da polícia...";
            case "heistMsgSuccess":
                return "🏆 O ASSALTO FOI UM SUCESSO! Escaparam: %survivors%. Presos: %caught%. Saque total: %payout% %pointsWord%!";
            case "heistMsgPartial":
                return "⚠️ O ASSALTO TEVE SUCESSO PARCIAL! Escaparam: %survivors%. Presos: %caught%. Saque roubado: %payout% %pointsWord%!";
            case "heistMsgFailed":
                return "💀 O ASSALTO FALHOU COMPLETAMENTE! A polícia pegou todos os ladrões (%caught%)! O banco continua seguro.";
            case "heistMsgStatusActive":
                return "🔍 STATUS: Assalto em andamento! Tempo para entrar: %remainingTime%s | Sua aposta: %userBet% | Pote total: %totalBet% %pointsWord% (%players% ladrões)";
            case "heistMsgStatusCooldown":
                return "⏳ STATUS: Nenhum assalto em andamento. O banco ficará bloqueado por mais %cooldown% segundos.";
            case "heistMsgStatusIdle":
                return "ℹ️ Nenhum assalto ativo no momento. Comece um com %command% <aposta> (%min% - %max% %pointsWord%)!";
            case "heistMsgNobodySurvivors":
                return "Ninguém";
            case "heistMsgNobodyCaught":
                return "Ninguém";
            case "heistMsgPointsApiError":
                return "❌ O serviço de pontos não está disponível ou não foi configurado corretamente. Tente novamente mais tarde.";
            case "heistMsgStatusNotJoined":
                return "Não entrou";
            case "heistMsgUpdateAvailable":
                return "🔔 Atualização do Bankheist disponível! Atual: v%currentVersion% → Nova: v%latestVersion% | %url%";
            case "heistMsgUpdateUpToDate":
                return "✅ O Bankheist está atualizado (v%currentVersion%).";
            case "heistMsgUpdateCheckFailed":
                return "⚠️ Falha ao verificar atualizações (atual: v%currentVersion%). Veja o log do Streamer.bot.";
            case "heistMsgUpdateDenied":
                return "❌ %user%, apenas o broadcaster pode verificar atualizações!";
            case "heistMsgUpdateDownloadSuccess":
                return "📦 Atualização v%latestVersion% salva (%filePath%) e copiada para a área de transferência! No Streamer.bot: Import → Ctrl+V → Import.";
            case "heistMsgUpdateDownloadFileOnly":
                return "📦 Atualização v%latestVersion% salva em: %filePath% (copie o conteúdo → Streamer.bot → Import).";
            case "heistMsgUpdateDownloadFailed":
                return "❌ Falha ao baixar a atualização v%latestVersion%. Veja o log do Streamer.bot.";
            case "heistMsgUpdateDownloadDenied":
                return "❌ %user%, apenas o broadcaster pode baixar atualizações!";
            case "heistWordPoints":
                return "pontos";
            default:
                return "";
        }
    }

    private string GetBuiltInTr(string key)
    {
        switch (key)
        {
            case "heistMsgSetupStarted":
                return "⚙️ Otomatik soygun sistemi kurulumu başlatılıyor...";
            case "heistMsgSetupCompleted":
                return "✅ Kurulum tamamlandı! Dil ve puan sistemi ayarları kaydedildi.";
            case "heistMsgSetupDenied":
                return "❌ %user%, %command% kurulumunu çalıştırma iznin yok! (Sadece moderatörler/yayıncı)";
            case "heistMsgStart":
                return "🚨 BANKA SOYGUNU! %user% bir soygun planlıyor! Katılmak için %command% <bahis> yaz! %remainingTime% saniyeniz var!";
            case "heistMsgJoined":
                return "✅ %user% soyguna %amount% %pointsWord% ile katıldı!";
            case "heistMsgReminder":
                return "⏰ Banka tekrar soyulabilir! Katılmak için %command% <bahis> (%min% - %max%) yaz!";
            case "heistMsgNotEnoughPoints":
                return "❌ %user%, yeterli %pointsWordTrPossessive% yok! Şu anki: %currentPoints%.";
            case "heistMsgInvalidBet":
                return "❌ Geçersiz bahis! Bahis %min% ile %max% %pointsWord% arasında olmalı (veya 'all').";
            case "heistMsgCooldown":
                return "⏳ Banka son soygundan sonra hâlâ alarmda! %cooldown% saniye daha bekle.";
            case "heistMsgAlreadyIn":
                return "⚠️ %user%, zaten soyguna katıldın!";
            case "heistMsgNotEnoughPlayers":
                return "❌ Soygun iptal edildi. En az %minPlayers% katılımcı gerekiyordu.";
            case "heistMsgProgress":
                return "💰 Ekip bankaya girdi! Alarm çalmaya başladı...";
            case "heistMsgGetaway":
                return "🚓 Ganimet çantada! Ekip polisten kaçmaya başladı...";
            case "heistMsgSuccess":
                return "🏆 SOYGUN BAŞARILI! Kaçanlar: %survivors%. Yakalananlar: %caught%. Toplam ganimet: %payout% %pointsWord%!";
            case "heistMsgPartial":
                return "⚠️ SOYGUN KISMEN BAŞARILI! Kaçanlar: %survivors%. Yakalananlar: %caught%. Çalınan %pointsWord%: %payout%!";
            case "heistMsgFailed":
                return "💀 SOYGUN TAMAMEN BAŞARISIZ OLDU! Polis tüm soyguncuları (%caught%) yakaladı! Banka güvende kaldı.";
            case "heistMsgStatusActive":
                return "🔍 DURUM: Soygun devam ediyor! Katılım süresi: %remainingTime%s | Bahsin: %userBet% | Toplam kasa: %totalBet% %pointsWord% (%players% soyguncu)";
            case "heistMsgStatusCooldown":
                return "⏳ DURUM: Şu anda soygun yok. Banka %cooldown% saniye daha kilitli.";
            case "heistMsgStatusIdle":
                return "ℹ️ Şu anda aktif soygun yok. %command% <bahis> (%min% - %max% %pointsWord%) ile başlat!";
            case "heistMsgNobodySurvivors":
                return "Kimse";
            case "heistMsgNobodyCaught":
                return "Kimse";
            case "heistMsgPointsApiError":
                return "❌ Puan servisi şu anda kullanılamıyor veya doğru yapılandırılmamış. Lütfen daha sonra tekrar dene.";
            case "heistMsgStatusNotJoined":
                return "Katılmadı";
            case "heistMsgUpdateAvailable":
                return "🔔 Bankheist güncellemesi mevcut! Mevcut: v%currentVersion% → Yeni: v%latestVersion% | %url%";
            case "heistMsgUpdateUpToDate":
                return "✅ Bankheist güncel (v%currentVersion%).";
            case "heistMsgUpdateCheckFailed":
                return "⚠️ Güncelleme kontrolü başarısız (mevcut: v%currentVersion%). Detaylar Streamer.bot günlüğünde.";
            case "heistMsgUpdateDenied":
                return "❌ %user%, güncelleme kontrolünü sadece yayıncı çalıştırabilir!";
            case "heistMsgUpdateDownloadSuccess":
                return "📦 v%latestVersion% güncellemesi kaydedildi (%filePath%) ve panoya kopyalandı! Streamer.bot: Import → Ctrl+V → Import.";
            case "heistMsgUpdateDownloadFileOnly":
                return "📦 v%latestVersion% güncellemesi kaydedildi: %filePath% (içeriği kopyala → Streamer.bot → Import).";
            case "heistMsgUpdateDownloadFailed":
                return "❌ v%latestVersion% güncellemesi indirilemedi. Detaylar Streamer.bot günlüğünde.";
            case "heistMsgUpdateDownloadDenied":
                return "❌ %user%, güncellemeleri sadece yayıncı indirebilir!";
            case "heistWordPoints":
                return "puan";
            default:
                return "";
        }
    }

    private string GetBuiltInNl(string key)
    {
        switch (key)
        {
            case "heistMsgSetupStarted":
                return "⚙️ Automatische bankoverval-setup wordt gestart...";
            case "heistMsgSetupCompleted":
                return "✅ Setup voltooid! Taal en puntensysteem zijn opgeslagen.";
            case "heistMsgSetupDenied":
                return "❌ %user%, je mag de setup voor %command% niet uitvoeren! (Alleen moderators/broadcaster)";
            case "heistMsgStart":
                return "🚨 BANKOVERVAL! %user% plant een overval! Typ %command% <inzet> om mee te doen! Jullie hebben %remainingTime% seconden!";
            case "heistMsgJoined":
                return "✅ %user% doet mee aan de overval met %amount% %pointsWord%!";
            case "heistMsgReminder":
                return "⏰ De bank kan weer worden overvallen! Typ %command% <inzet> (%min% - %max%) om mee te doen!";
            case "heistMsgNotEnoughPoints":
                return "❌ %user%, je hebt niet genoeg %pointsWord%! Je hebt nu: %currentPoints%.";
            case "heistMsgInvalidBet":
                return "❌ Ongeldige inzet! De inzet moet tussen %min% en %max% %pointsWord% liggen (of 'all').";
            case "heistMsgCooldown":
                return "⏳ De bank is na de laatste overval nog op zijn hoede! Wacht nog %cooldown% seconden.";
            case "heistMsgAlreadyIn":
                return "⚠️ %user%, je doet al mee aan de overval!";
            case "heistMsgNotEnoughPlayers":
                return "❌ De overval is geannuleerd. Er waren minimaal %minPlayers% deelnemer(s) nodig.";
            case "heistMsgProgress":
                return "💰 De crew is de bank binnen! Het alarm gaat af...";
            case "heistMsgGetaway":
                return "🚓 De buit is binnen! De crew slaat op de vlucht voor de politie...";
            case "heistMsgSuccess":
                return "🏆 DE OVERVAL IS GELUKT! Ontsnapt: %survivors%. Gepakt: %caught%. Totale buit: %payout% %pointsWord%!";
            case "heistMsgPartial":
                return "⚠️ DE OVERVAL WAS GEDEELTELIJK GELUKT! Ontsnapt: %survivors%. Gepakt: %caught%. Gestolen %pointsWord%: %payout%!";
            case "heistMsgFailed":
                return "💀 DE OVERVAL IS VOLLEDIG MISLUKT! De politie heeft alle overvallers (%caught%) gepakt! De bank blijft beveiligd.";
            case "heistMsgStatusActive":
                return "🔍 STATUS: Overval bezig! Tijd om mee te doen: %remainingTime%s | Jouw inzet: %userBet% | Totale pot: %totalBet% %pointsWord% (%players% overvallers)";
            case "heistMsgStatusCooldown":
                return "⏳ STATUS: Er loopt geen overval. De bank is nog %cooldown% seconden gesloten.";
            case "heistMsgStatusIdle":
                return "ℹ️ Er is nu geen overval actief. Start er een met %command% <inzet> (%min% - %max% %pointsWord%)!";
            case "heistMsgNobodySurvivors":
                return "Niemand";
            case "heistMsgNobodyCaught":
                return "Niemand";
            case "heistMsgPointsApiError":
                return "❌ De puntenservice is niet beschikbaar of niet goed ingesteld. Probeer het later opnieuw.";
            case "heistMsgStatusNotJoined":
                return "Niet meegedaan";
            case "heistMsgUpdateAvailable":
                return "🔔 Bankheist-update beschikbaar! Huidig: v%currentVersion% → Nieuw: v%latestVersion% | %url%";
            case "heistMsgUpdateUpToDate":
                return "✅ Bankheist is up-to-date (v%currentVersion%).";
            case "heistMsgUpdateCheckFailed":
                return "⚠️ Updatecontrole mislukt (huidig: v%currentVersion%). Bekijk het Streamer.bot-logboek.";
            case "heistMsgUpdateDenied":
                return "❌ %user%, alleen de broadcaster mag op updates controleren!";
            case "heistMsgUpdateDownloadSuccess":
                return "📦 Update v%latestVersion% opgeslagen (%filePath%) en naar het klembord gekopieerd! In Streamer.bot: Import → Ctrl+V → Import.";
            case "heistMsgUpdateDownloadFileOnly":
                return "📦 Update v%latestVersion% opgeslagen in: %filePath% (kopieer de inhoud → Streamer.bot → Import).";
            case "heistMsgUpdateDownloadFailed":
                return "❌ Downloaden van update v%latestVersion% mislukt. Bekijk het Streamer.bot-logboek.";
            case "heistMsgUpdateDownloadDenied":
                return "❌ %user%, alleen de broadcaster mag updates downloaden!";
            case "heistWordPoints":
                return "punten";
            default:
                return "";
        }
    }

    private string GetBuiltInPl(string key)
    {
        switch (key)
        {
            case "heistMsgSetupStarted":
                return "⚙️ Uruchamianie automatycznej konfiguracji napadu...";
            case "heistMsgSetupCompleted":
                return "✅ Konfiguracja zakończona! Język i system punktów zostały zapisane.";
            case "heistMsgSetupDenied":
                return "❌ %user%, nie masz uprawnień do uruchomienia konfiguracji %command%! (Tylko moderatorzy/broadcaster)";
            case "heistMsgStart":
                return "🚨 NAPAD NA BANK! %user% planuje skok! Wpisz %command% <stawka>, aby dołączyć! Macie %remainingTime% sekund!";
            case "heistMsgJoined":
                return "✅ %user% dołącza do napadu ze stawką %amount% %pointsWordGenitive%!";
            case "heistMsgReminder":
                return "⏰ Bank można znowu obrabować! Wpisz %command% <stawka> (%min% - %max%), aby dołączyć!";
            case "heistMsgNotEnoughPoints":
                return "❌ %user%, nie masz wystarczająco %pointsWordGenitive%! Masz teraz: %currentPoints%.";
            case "heistMsgInvalidBet":
                return "❌ Nieprawidłowa stawka! Musi wynosić od %min% do %max% %pointsWordGenitive% (albo 'all').";
            case "heistMsgCooldown":
                return "⏳ Bank nadal jest czujny po ostatnim napadzie! Poczekaj jeszcze %cooldown% sekund.";
            case "heistMsgAlreadyIn":
                return "⚠️ %user%, już bierzesz udział w napadzie!";
            case "heistMsgNotEnoughPlayers":
                return "❌ Napad został anulowany. Wymagano co najmniej %minPlayers% uczestnika/uczestników.";
            case "heistMsgProgress":
                return "💰 Ekipa weszła do banku! Alarm się włączył...";
            case "heistMsgGetaway":
                return "🚓 Łup jest w torbie! Ekipa ucieka przed policją...";
            case "heistMsgSuccess":
                return "🏆 NAPAD SIĘ UDAŁ! Uciekli: %survivors%. Złapani: %caught%. Łączny łup: %payout% %pointsWordGenitive%!";
            case "heistMsgPartial":
                return "⚠️ NAPAD UDAŁ SIĘ CZĘŚCIOWO! Uciekli: %survivors%. Złapani: %caught%. Zdobyte %pointsWord%: %payout%!";
            case "heistMsgFailed":
                return "💀 NAPAD CAŁKOWICIE SIĘ NIE UDAŁ! Policja złapała wszystkich rabusiów (%caught%)! Bank pozostaje bezpieczny.";
            case "heistMsgStatusActive":
                return "🔍 STATUS: Napad trwa! Czas na dołączenie: %remainingTime%s | Twoja stawka: %userBet% | Cała pula: %totalBet% %pointsWordGenitive% (%players% rabusiów)";
            case "heistMsgStatusCooldown":
                return "⏳ STATUS: Żaden napad nie trwa. Bank będzie zamknięty jeszcze przez %cooldown% sekund.";
            case "heistMsgStatusIdle":
                return "ℹ️ Teraz nie ma aktywnego napadu. Rozpocznij go przez %command% <stawka> (%min% - %max% %pointsWordGenitive%)!";
            case "heistMsgNobodySurvivors":
                return "Nikt";
            case "heistMsgNobodyCaught":
                return "Nikt";
            case "heistMsgPointsApiError":
                return "❌ Usługa punktów jest niedostępna albo nie jest poprawnie skonfigurowana. Spróbuj ponownie później.";
            case "heistMsgStatusNotJoined":
                return "Nie dołączono";
            case "heistMsgUpdateAvailable":
                return "🔔 Dostępna aktualizacja Bankheist! Obecna: v%currentVersion% → Nowa: v%latestVersion% | %url%";
            case "heistMsgUpdateUpToDate":
                return "✅ Bankheist jest aktualny (v%currentVersion%).";
            case "heistMsgUpdateCheckFailed":
                return "⚠️ Sprawdzanie aktualizacji nie powiodło się (obecna: v%currentVersion%). Sprawdź log Streamer.bot.";
            case "heistMsgUpdateDenied":
                return "❌ %user%, tylko streamer może sprawdzać aktualizacje!";
            case "heistMsgUpdateDownloadSuccess":
                return "📦 Aktualizacja v%latestVersion% zapisana (%filePath%) i skopiowana do schowka! W Streamer.bot: Import → Ctrl+V → Import.";
            case "heistMsgUpdateDownloadFileOnly":
                return "📦 Aktualizacja v%latestVersion% zapisana w: %filePath% (skopiuj zawartość → Streamer.bot → Import).";
            case "heistMsgUpdateDownloadFailed":
                return "❌ Pobieranie aktualizacji v%latestVersion% nie powiodło się. Sprawdź log Streamer.bot.";
            case "heistMsgUpdateDownloadDenied":
                return "❌ %user%, tylko streamer może pobierać aktualizacje!";
            case "heistWordPoints":
                return "punkty";
            default:
                return "";
        }
    }

    // =========================================================================
    // ARGUMENT & CONFIG HELPERS
    // =========================================================================
    private string GetArgString(string key)
    {
        try
        {
            if (CPH.TryGetArg(key, out string strVal) && strVal != null)
                return strVal.Trim();

            if (CPH.TryGetArg(key, out object objVal) && objVal != null)
                return objVal.ToString().Trim();
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Failed to read argument '{key}': {ex.Message}");
        }

        return "";
    }

    private bool IsArgTrue(string key)
    {
        try
        {
            if (CPH.TryGetArg(key, out bool boolVal))
                return boolVal;

            string strVal = GetArgString(key).ToLowerInvariant();
            return strVal == "true" || strVal == "1";
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Failed to evaluate bool argument '{key}': {ex.Message}");
            return false;
        }
    }

    private string GetGlobalStringRaw(string key)
    {
        try
        {
            string raw = CPH.GetGlobalVar<string>(key, true);
            if (!string.IsNullOrEmpty(raw))
            {
                string val = raw.Trim();
                if (!string.IsNullOrEmpty(val))
                    return val;
            }

            string rawNonPersisted = CPH.GetGlobalVar<string>(key, false);
            if (!string.IsNullOrEmpty(rawNonPersisted))
            {
                string val = rawNonPersisted.Trim();
                if (!string.IsNullOrEmpty(val))
                    return val;
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Failed to read global '{key}': {ex.Message}");
        }

        return "";
    }

    private string GetOptionalConfigString(string key)
    {
        try
        {
            BankheistSettings s = GetLoadedSettings();
            if (s != null && TryGetSettingValue(s, key, out string jsonVal))
                return jsonVal ?? "";

            string argVal = GetArgString(key);
            if (!string.IsNullOrEmpty(argVal))
                return argVal;

            string globalVal = GetGlobalStringRaw(key);
            if (!string.IsNullOrEmpty(globalVal))
                return globalVal;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Failed to read optional config '{key}': {ex.Message}");
        }

        return "";
    }

    private string GetConfigString(string key, string defaultValue)
    {
        try
        {
            BankheistSettings s = GetLoadedSettings();
            if (s != null && TryGetSettingValue(s, key, out string jsonVal))
                return jsonVal ?? defaultValue;

            string argVal = GetArgString(key);
            if (!string.IsNullOrEmpty(argVal))
                return argVal;

            string globalVal = GetGlobalStringRaw(key);
            if (!string.IsNullOrEmpty(globalVal))
                return globalVal;

            return defaultValue;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Failed to read string config '{key}': {ex.Message}");
            return defaultValue;
        }
    }

    private long GetConfigLong(string key, long defaultValue)
    {
        try
        {
            BankheistSettings s = GetLoadedSettings();
            if (s != null && TryGetSettingValue(s, key, out string jsonVal) && TryConvertToLong(jsonVal, out long parsedJson))
                return parsedJson;

            string argVal = GetArgString(key);
            if (!string.IsNullOrEmpty(argVal) && TryConvertToLong(argVal, out long parsedArg))
                return parsedArg;

            string raw = GetGlobalStringRaw(key);
            if (!string.IsNullOrEmpty(raw) && TryConvertToLong(raw, out long parsedGlobal))
                return parsedGlobal;

            return defaultValue;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Failed to read long config '{key}': {ex.Message}");
            return defaultValue;
        }
    }

    private int GetConfigInt(string key, int defaultValue)
    {
        try
        {
            BankheistSettings s = GetLoadedSettings();
            if (s != null && TryGetSettingValue(s, key, out string jsonVal) && TryConvertToInt(jsonVal, out int parsedJson))
                return parsedJson;

            string argVal = GetArgString(key);
            if (!string.IsNullOrEmpty(argVal) && TryConvertToInt(argVal, out int parsedArg))
                return parsedArg;

            string raw = GetGlobalStringRaw(key);
            if (!string.IsNullOrEmpty(raw) && TryConvertToInt(raw, out int parsedGlobal))
                return parsedGlobal;

            return defaultValue;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Failed to read int config '{key}': {ex.Message}");
            return defaultValue;
        }
    }

    private double GetConfigDouble(string key, double defaultValue)
    {
        try
        {
            BankheistSettings s = GetLoadedSettings();
            if (s != null && TryGetSettingValue(s, key, out string jsonVal) && TryConvertToDouble(jsonVal, out double parsedJson))
                return parsedJson;

            string argVal = GetArgString(key);
            if (!string.IsNullOrEmpty(argVal) && TryConvertToDouble(argVal, out double parsedArg))
                return parsedArg;

            string raw = GetGlobalStringRaw(key);
            if (!string.IsNullOrEmpty(raw) && TryConvertToDouble(raw, out double parsedGlobal))
                return parsedGlobal;

            return defaultValue;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Failed to read double config '{key}': {ex.Message}");
            return defaultValue;
        }
    }

    private void SyncOptionalStringArg(string key)
    {
        string argVal = GetArgString(key);
        if (!string.IsNullOrEmpty(argVal))
            CPH.SetGlobalVar(key, argVal, true);
    }

    private void SyncOptionalLongArg(string key)
    {
        string argVal = GetArgString(key);
        if (string.IsNullOrEmpty(argVal))
            return;

        if (TryConvertToLong(argVal, out long parsed))
            CPH.SetGlobalVar(key, parsed, true);
        else
            CPH.LogWarn($"[Bankheist] Invalid long argument '{key}'='{argVal}', keeping previous value.");
    }

    private void SyncOptionalIntArg(string key)
    {
        string argVal = GetArgString(key);
        if (string.IsNullOrEmpty(argVal))
            return;

        if (TryConvertToInt(argVal, out int parsed))
            CPH.SetGlobalVar(key, parsed, true);
        else
            CPH.LogWarn($"[Bankheist] Invalid int argument '{key}'='{argVal}', keeping previous value.");
    }

    private void SyncOptionalDoubleArg(string key)
    {
        string argVal = GetArgString(key);
        if (string.IsNullOrEmpty(argVal))
            return;

        if (TryConvertToDouble(argVal, out double parsed))
            CPH.SetGlobalVar(key, parsed.ToString(CultureInfo.InvariantCulture), true);
        else
            CPH.LogWarn($"[Bankheist] Invalid double argument '{key}'='{argVal}', keeping previous value.");
    }

    private string CleanNumericString(object raw)
    {
        if (raw == null)
            return "";

        return raw.ToString().Trim().Trim('"', '\'').Trim();
    }

    private bool TryConvertToLong(object raw, out long value)
    {
        value = 0;
        if (raw == null)
            return false;

        if (raw is long l)
        {
            value = l;
            return true;
        }

        if (raw is int i)
        {
            value = i;
            return true;
        }

        string str = CleanNumericString(raw);
        return long.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private bool TryConvertToInt(object raw, out int value)
    {
        value = 0;
        if (raw == null)
            return false;

        if (raw is int i)
        {
            value = i;
            return true;
        }

        string str = CleanNumericString(raw);
        return int.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private bool TryConvertToDouble(object raw, out double value)
    {
        value = 0;
        if (raw == null)
            return false;

        if (raw is double d)
        {
            value = d;
            return true;
        }

        string str = CleanNumericString(raw).Replace(',', '.');
        return double.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    // =========================================================================
    // V3.0 JSON SETTINGS ENGINE, BACKUPS, MIGRATION & SEPARATE JWT SECRET
    // =========================================================================
    private bool TryGetSettingValue(BankheistSettings s, string key, out string value)
    {
        value = null;
        if (s == null || string.IsNullOrEmpty(key))
            return false;

        switch (key)
        {
            case "heistPointsSystem": value = NormalizePointsSystem(s.PointsSystem); return true;
            case "heistPointsVariable": value = string.IsNullOrWhiteSpace(s.PointsVariable) ? "points" : s.PointsVariable.Trim(); return true;
            case "heistDefaultPoints": value = Math.Max(0, s.DefaultPoints).ToString(CultureInfo.InvariantCulture); return true;
            case "heistStreamElementsChannelId": value = (s.StreamElementsChannelId ?? "").Trim(); return true;
            case "heistPointsApiTimeoutMs": value = Math.Max(1000, s.PointsApiTimeoutMs).ToString(CultureInfo.InvariantCulture); return true;
            case "heistWordPoints": value = (s.WordPoints ?? "").Trim(); return true;
            case "heistMinBet": value = Math.Max(1, s.MinBet).ToString(CultureInfo.InvariantCulture); return true;
            case "heistMaxBet": value = Math.Max(Math.Max(1, s.MinBet), s.MaxBet).ToString(CultureInfo.InvariantCulture); return true;
            case "heistMinParticipants": value = Math.Max(1, s.MinParticipants).ToString(CultureInfo.InvariantCulture); return true;
            case "heistWinMultiplier": value = (s.WinMultiplier > 0 ? s.WinMultiplier : 1.8).ToString(CultureInfo.InvariantCulture); return true;
            case "heistJoinTime": value = Math.Max(1, s.JoinTime).ToString(CultureInfo.InvariantCulture); return true;
            case "heistHeistDuration": value = Math.Max(0, s.HeistDuration).ToString(CultureInfo.InvariantCulture); return true;
            case "heistGetawayDuration": value = Math.Max(0, s.GetawayDuration).ToString(CultureInfo.InvariantCulture); return true;
            case "heistCooldown": value = Math.Max(0, s.Cooldown).ToString(CultureInfo.InvariantCulture); return true;
            case "heistChanceBroadcaster": value = ClampPercentage(s.ChanceBroadcaster).ToString(CultureInfo.InvariantCulture); return true;
            case "heistChanceMod": value = ClampPercentage(s.ChanceMod).ToString(CultureInfo.InvariantCulture); return true;
            case "heistChanceVip": value = ClampPercentage(s.ChanceVip).ToString(CultureInfo.InvariantCulture); return true;
            case "heistChanceUser": value = ClampPercentage(s.ChanceUser).ToString(CultureInfo.InvariantCulture); return true;
            case "heistSurvivalBonusPerStep": value = ClampSurvivalBonus(s.SurvivalBonusPerStep).ToString("0.##", CultureInfo.InvariantCulture); return true;
            case "heistSurvivalBonusStepPlayers": value = Math.Max(1, s.SurvivalBonusStepPlayers).ToString(CultureInfo.InvariantCulture); return true;
            case "heistSoundsEnabled": value = s.SoundsEnabled ? "true" : "false"; return true;
            case "heistSoundSfxVolume": value = ClampPercentage(s.SoundSfxVolume).ToString(CultureInfo.InvariantCulture); return true;
            case "heistSoundBgmVolume": value = ClampPercentage(s.SoundBgmVolume).ToString(CultureInfo.InvariantCulture); return true;
            case "heistSoundStart": value = (s.SoundStart ?? "").Trim(); return true;
            case "heistSoundAbort": value = (s.SoundAbort ?? "").Trim(); return true;
            case "heistSoundSuccess": value = (s.SoundSuccess ?? "").Trim(); return true;
            case "heistSoundPartial": value = (s.SoundPartial ?? "").Trim(); return true;
            case "heistSoundFailed": value = (s.SoundFailed ?? "").Trim(); return true;
            case "heistSoundBgmWaiting": value = (s.SoundBgmWaiting ?? "").Trim(); return true;
            case "heistSoundBgmHeist": value = (s.SoundBgmHeist ?? "").Trim(); return true;
            case "heistSoundBgmGetaway": value = (s.SoundBgmGetaway ?? "").Trim(); return true;
            case "heistJoinTimerId": value = (s.JoinTimerId ?? "").Trim(); return true;
            case "heistCooldownTimerId": value = (s.CooldownTimerId ?? "").Trim(); return true;
            case "heistDebugApiErrors": value = s.DebugApiErrors ? "true" : "false"; return true;
            case "heistLanguage": value = NormalizeLanguage(s.Language); return true;
            case "heistUpdateChannel": value = NormalizeUpdateChannel(s.UpdateChannel); return true;
            case "heistCheckForUpdates": value = s.CheckForUpdates ? "true" : "false"; return true;
            case "heistUpdateNotifyChat": value = s.UpdateNotifyChat ? "true" : "false"; return true;
        }

        if (s.CustomMessages != null && s.CustomMessages.TryGetValue(key, out string customMsg))
        {
            value = customMsg ?? "";
            return true;
        }

        return false;
    }

    private BankheistSettings GetLoadedSettings()
    {
        string path = GetSettingsFilePath();
        lock (SettingsLock)
        {
            try
            {
                if (File.Exists(path))
                {
                    DateTime writeUtc = File.GetLastWriteTimeUtc(path);
                    if (CachedSettings != null &&
                        string.Equals(CachedSettingsPath, path, StringComparison.OrdinalIgnoreCase) &&
                        CachedSettingsWriteUtc == writeUtc)
                    {
                        return CachedSettings;
                    }

                    string json = File.ReadAllText(path, Encoding.UTF8);
                    BankheistSettings loaded = JsonConvert.DeserializeObject<BankheistSettings>(json);
                    loaded = NormalizeSettings(loaded);
                    CachedSettings = loaded;
                    CachedSettingsWriteUtc = writeUtc;
                    CachedSettingsPath = path;
                    return CachedSettings;
                }
            }
            catch (Exception ex)
            {
                CPH.LogWarn($"[Bankheist] Could not load settings.json: {SanitizeLogText(ex.Message)}");
            }

            // First run on v3.0: migrate existing v2.5.1 settings if available, or initialize defaults
            BankheistSettings migrated = BuildSettingsFromLegacyState();
            SaveSettingsWithBackupInternal(migrated, false);
            return CachedSettings;
        }
    }

    private BankheistSettings NormalizeSettings(BankheistSettings s)
    {
        BankheistSettings def = BankheistSettings.CreateDefaults();
        if (s == null)
            return def;

        s.SchemaVersion = 1;
        s.PointsSystem = NormalizePointsSystem(s.PointsSystem);
        s.PointsVariable = string.IsNullOrWhiteSpace(s.PointsVariable) ? def.PointsVariable : s.PointsVariable.Trim();
        s.DefaultPoints = Math.Max(0, s.DefaultPoints);
        s.StreamElementsChannelId = (s.StreamElementsChannelId ?? "").Trim();
        s.PointsApiTimeoutMs = s.PointsApiTimeoutMs < 1000 ? def.PointsApiTimeoutMs : s.PointsApiTimeoutMs;
        s.WordPoints = (s.WordPoints ?? "").Trim();

        s.MinBet = Math.Max(1, s.MinBet);
        s.MaxBet = Math.Max(s.MinBet, s.MaxBet);
        s.MinParticipants = Math.Max(1, s.MinParticipants);
        s.WinMultiplier = s.WinMultiplier > 0 ? s.WinMultiplier : def.WinMultiplier;
        s.JoinTime = Math.Max(1, s.JoinTime);
        s.HeistDuration = Math.Max(0, s.HeistDuration);
        s.GetawayDuration = Math.Max(0, s.GetawayDuration);
        s.Cooldown = Math.Max(0, s.Cooldown);

        s.ChanceBroadcaster = ClampPercentage(s.ChanceBroadcaster);
        s.ChanceMod = ClampPercentage(s.ChanceMod);
        s.ChanceVip = ClampPercentage(s.ChanceVip);
        s.ChanceUser = ClampPercentage(s.ChanceUser);
        s.SurvivalBonusPerStep = ClampSurvivalBonus(s.SurvivalBonusPerStep);
        s.SurvivalBonusStepPlayers = s.SurvivalBonusStepPlayers < 1 ? def.SurvivalBonusStepPlayers : s.SurvivalBonusStepPlayers;

        s.SoundSfxVolume = ClampPercentage(s.SoundSfxVolume);
        s.SoundBgmVolume = ClampPercentage(s.SoundBgmVolume);
        s.SoundStart = NormalizeAudioSettingPath(s.SoundStart, DefaultSoundStartFile);
        s.SoundAbort = NormalizeAudioSettingPath(s.SoundAbort, DefaultSoundAbortFile);
        s.SoundSuccess = NormalizeAudioSettingPath(s.SoundSuccess, DefaultSoundSuccessFile);
        s.SoundPartial = NormalizeAudioSettingPath(s.SoundPartial, DefaultSoundPartialFile);
        s.SoundFailed = NormalizeAudioSettingPath(s.SoundFailed, DefaultSoundFailedFile);
        s.SoundBgmWaiting = NormalizeAudioSettingPath(s.SoundBgmWaiting, DefaultSoundBgmWaitingFile);
        s.SoundBgmHeist = NormalizeAudioSettingPath(s.SoundBgmHeist, DefaultSoundBgmHeistFile);
        s.SoundBgmGetaway = NormalizeAudioSettingPath(s.SoundBgmGetaway, DefaultSoundBgmGetawayFile);

        s.JoinTimerId = string.IsNullOrWhiteSpace(s.JoinTimerId) ? def.JoinTimerId : s.JoinTimerId.Trim();
        s.CooldownTimerId = string.IsNullOrWhiteSpace(s.CooldownTimerId) ? def.CooldownTimerId : s.CooldownTimerId.Trim();

        s.Language = NormalizeLanguage(s.Language);
        s.UpdateChannel = NormalizeUpdateChannel(s.UpdateChannel);

        var cleanMsgs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (s.CustomMessages != null)
        {
            foreach (var kvp in s.CustomMessages)
            {
                if (!string.IsNullOrWhiteSpace(kvp.Key) && kvp.Value != null)
                    cleanMsgs[kvp.Key] = kvp.Value;
            }
        }
        s.CustomMessages = cleanMsgs;
        return s;
    }

    private string ReadLegacyString(string key, string fallback)
    {
        string arg = GetArgString(key);
        if (!string.IsNullOrEmpty(arg))
            return arg;
        string glob = GetGlobalStringRaw(key);
        if (!string.IsNullOrEmpty(glob))
            return glob;
        return fallback;
    }

    private BankheistSettings BuildSettingsFromLegacyState()
    {
        BankheistSettings s = BankheistSettings.CreateDefaults();

        s.PointsSystem = NormalizePointsSystem(ReadLegacyString("heistPointsSystem", s.PointsSystem));
        s.PointsVariable = ReadLegacyString("heistPointsVariable", s.PointsVariable);
        if (TryConvertToLong(ReadLegacyString("heistDefaultPoints", ""), out long defPts)) s.DefaultPoints = defPts;
        s.StreamElementsChannelId = ReadLegacyString("heistStreamElementsChannelId", s.StreamElementsChannelId);
        if (TryConvertToInt(ReadLegacyString("heistPointsApiTimeoutMs", ""), out int apiTimeout)) s.PointsApiTimeoutMs = apiTimeout;

        string legacyWord = ReadLegacyString("heistWordPoints", null);
        if (legacyWord != null) s.WordPoints = legacyWord;

        if (TryConvertToLong(ReadLegacyString("heistMinBet", ""), out long minBet)) s.MinBet = minBet;
        if (TryConvertToLong(ReadLegacyString("heistMaxBet", ""), out long maxBet)) s.MaxBet = maxBet;
        if (TryConvertToInt(ReadLegacyString("heistMinParticipants", ""), out int minP)) s.MinParticipants = minP;
        if (TryConvertToDouble(ReadLegacyString("heistWinMultiplier", ""), out double mult)) s.WinMultiplier = mult;
        if (TryConvertToInt(ReadLegacyString("heistJoinTime", ""), out int joinT)) s.JoinTime = joinT;
        if (TryConvertToInt(ReadLegacyString("heistHeistDuration", ""), out int heistDur)) s.HeistDuration = heistDur;
        if (TryConvertToInt(ReadLegacyString("heistGetawayDuration", ""), out int getawayDur)) s.GetawayDuration = getawayDur;
        if (TryConvertToInt(ReadLegacyString("heistCooldown", ""), out int cd)) s.Cooldown = cd;

        if (TryConvertToInt(ReadLegacyString("heistChanceBroadcaster", ""), out int cBc)) s.ChanceBroadcaster = cBc;
        if (TryConvertToInt(ReadLegacyString("heistChanceMod", ""), out int cMod)) s.ChanceMod = cMod;
        if (TryConvertToInt(ReadLegacyString("heistChanceVip", ""), out int cVip)) s.ChanceVip = cVip;
        if (TryConvertToInt(ReadLegacyString("heistChanceUser", ""), out int cUsr)) s.ChanceUser = cUsr;
        if (TryConvertToDouble(ReadLegacyString("heistSurvivalBonusPerStep", ""), out double sBonus)) s.SurvivalBonusPerStep = sBonus;
        if (TryConvertToInt(ReadLegacyString("heistSurvivalBonusStepPlayers", ""), out int sStep)) s.SurvivalBonusStepPlayers = sStep;

        string sndEn = ReadLegacyString("heistSoundsEnabled", "").Trim().ToLowerInvariant();
        if (sndEn == "true" || sndEn == "1") s.SoundsEnabled = true;
        else if (sndEn == "false" || sndEn == "0") s.SoundsEnabled = false;
        if (TryConvertToInt(ReadLegacyString("heistSoundSfxVolume", ""), out int sfxVol)) s.SoundSfxVolume = sfxVol;
        if (TryConvertToInt(ReadLegacyString("heistSoundBgmVolume", ""), out int bgmVol)) s.SoundBgmVolume = bgmVol;
        s.SoundStart = ReadLegacyString("heistSoundStart", s.SoundStart);
        s.SoundAbort = ReadLegacyString("heistSoundAbort", s.SoundAbort);
        s.SoundSuccess = ReadLegacyString("heistSoundSuccess", s.SoundSuccess);
        s.SoundPartial = ReadLegacyString("heistSoundPartial", s.SoundPartial);
        s.SoundFailed = ReadLegacyString("heistSoundFailed", s.SoundFailed);
        s.SoundBgmWaiting = ReadLegacyString("heistSoundBgmWaiting", s.SoundBgmWaiting);
        s.SoundBgmHeist = ReadLegacyString("heistSoundBgmHeist", s.SoundBgmHeist);
        s.SoundBgmGetaway = ReadLegacyString("heistSoundBgmGetaway", s.SoundBgmGetaway);

        string legacyJoinTimer = ReadLegacyString("heistJoinTimerId", "");
        if (!string.IsNullOrWhiteSpace(legacyJoinTimer)) s.JoinTimerId = legacyJoinTimer.Trim();
        string legacyCdTimer = ReadLegacyString("heistCooldownTimerId", "");
        if (!string.IsNullOrWhiteSpace(legacyCdTimer)) s.CooldownTimerId = legacyCdTimer.Trim();

        string dbg = ReadLegacyString("heistDebugApiErrors", "").Trim().ToLowerInvariant();
        if (dbg == "true" || dbg == "1") s.DebugApiErrors = true;
        else if (dbg == "false" || dbg == "0") s.DebugApiErrors = false;

        string chkUpd = ReadLegacyString("heistCheckForUpdates", "").Trim().ToLowerInvariant();
        if (chkUpd == "true" || chkUpd == "1") s.CheckForUpdates = true;
        else if (chkUpd == "false" || chkUpd == "0") s.CheckForUpdates = false;

        string notifyUpd = ReadLegacyString("heistUpdateNotifyChat", "").Trim().ToLowerInvariant();
        if (notifyUpd == "true" || notifyUpd == "1") s.UpdateNotifyChat = true;
        else if (notifyUpd == "false" || notifyUpd == "0") s.UpdateNotifyChat = false;

        s.Language = NormalizeLanguage(ReadLegacyString("heistLanguage", s.Language));
        s.UpdateChannel = NormalizeUpdateChannel(ReadLegacyString(VarUpdateChannel, s.UpdateChannel));

        foreach (string key in MessageKeys)
        {
            string val = ReadLegacyString(key, "");
            if (!string.IsNullOrEmpty(val))
                s.CustomMessages[key] = val;
        }

        // Migrate legacy StreamElements JWT into separate local secret file if not yet present
        string legacyJwt = ReadLegacyString("heistStreamElementsJwt", "").Trim();
        if (!string.IsNullOrEmpty(legacyJwt) && string.IsNullOrEmpty(ReadStreamElementsJwtFileOnly()))
        {
            SaveStreamElementsJwt(legacyJwt);
        }

        return NormalizeSettings(s);
    }

    private bool SaveSettingsWithBackup(BankheistSettings settings, bool createBackup = true)
    {
        lock (SettingsLock)
        {
            return SaveSettingsWithBackupInternal(settings, createBackup);
        }
    }

    private bool SaveSettingsWithBackupInternal(BankheistSettings settings, bool createBackup)
    {
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            BankheistSettings normalized = NormalizeSettings(settings);

            string dataDir = GetDataDirectory();
            Directory.CreateDirectory(dataDir);
            string path = GetSettingsFilePath();

            if (createBackup && File.Exists(path))
            {
                try
                {
                    string backupsDir = GetBackupsDirectory();
                    Directory.CreateDirectory(backupsDir);
                    string stamp = GetUtcNow().ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                    string backupFile = Path.Combine(backupsDir, "settings_" + stamp + ".json");
                    File.Copy(path, backupFile, true);
                    PruneOldBackups(backupsDir, MaxSettingsBackups);
                }
                catch (Exception bakEx)
                {
                    CPH.LogWarn($"[Bankheist] Backup creation warning: {SanitizeLogText(bakEx.Message)}");
                }
            }

            string json = JsonConvert.SerializeObject(normalized, Formatting.Indented);
            string tmpPath = path + ".tmp";
            File.WriteAllText(tmpPath, json, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Replace(tmpPath, path, null);
            }
            else
            {
                File.Move(tmpPath, path);
            }

            CachedSettings = normalized;
            CachedSettingsPath = path;
            CachedSettingsWriteUtc = File.GetLastWriteTimeUtc(path);

            CPH.SetGlobalVar(VarUpdateChannel, normalized.UpdateChannel, true);
            CPH.SetGlobalVar(VarLanguage, normalized.Language, true);
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] Failed to save settings.json: {SanitizeLogText(ex.Message)}");
            return false;
        }
    }

    private void PruneOldBackups(string backupsDir, int keepCount)
    {
        try
        {
            string[] files = Directory.GetFiles(backupsDir, "settings_*.json");
            if (files.Length <= keepCount)
                return;

            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            int toDelete = files.Length - keepCount;
            for (int i = 0; i < toDelete; i++)
            {
                try { File.Delete(files[i]); } catch { }
            }
        }
        catch { }
    }

    // Windows DPAPI (ProtectedData, CurrentUser scope) via Reflection so no extra .sb DLL reference is required.
    // Remains backwards-compatible with manually created plaintext secret files.
    private const string DpapiSecretPrefix = "dpapi:";

    private static bool ResolveProtectedDataTypes(out Type pdType, out Type scopeType)
    {
        pdType = Type.GetType("System.Security.Cryptography.ProtectedData, System.Security, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", false)
            ?? Type.GetType("System.Security.Cryptography.ProtectedData, System.Security.Cryptography.ProtectedData", false)
            ?? Type.GetType("System.Security.Cryptography.ProtectedData, System.Security", false);
        scopeType = Type.GetType("System.Security.Cryptography.DataProtectionScope, System.Security, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", false)
            ?? Type.GetType("System.Security.Cryptography.DataProtectionScope, System.Security.Cryptography.ProtectedData", false)
            ?? Type.GetType("System.Security.Cryptography.DataProtectionScope, System.Security", false);
        if (pdType == null || scopeType == null)
        {
            try
            {
                System.Reflection.Assembly asm = System.Reflection.Assembly.Load("System.Security, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a");
                if (asm != null)
                {
                    pdType = asm.GetType("System.Security.Cryptography.ProtectedData", false);
                    scopeType = asm.GetType("System.Security.Cryptography.DataProtectionScope", false);
                }
            }
            catch { }
        }
        return pdType != null && scopeType != null;
    }

    private static bool TryProtectSecretDpapi(string plainText, out string protectedText)
    {
        protectedText = null;
        try
        {
            if (!ResolveProtectedDataTypes(out Type pdType, out Type scopeType))
                return false;

            object currentUserScope = Enum.Parse(scopeType, "CurrentUser");
            var method = pdType.GetMethod("Protect", new Type[] { typeof(byte[]), typeof(byte[]), scopeType });
            if (method == null)
                return false;

            byte[] plainBytes = new UTF8Encoding(false).GetBytes(plainText);
            byte[] cipherBytes = (byte[])method.Invoke(null, new object[] { plainBytes, null, currentUserScope });
            if (cipherBytes == null || cipherBytes.Length == 0)
                return false;

            protectedText = DpapiSecretPrefix + Convert.ToBase64String(cipherBytes);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryUnprotectSecretDpapi(string storedText, out string plainText)
    {
        plainText = null;
        try
        {
            if (string.IsNullOrEmpty(storedText) || !storedText.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
                return false;

            if (!ResolveProtectedDataTypes(out Type pdType, out Type scopeType))
                return false;

            object currentUserScope = Enum.Parse(scopeType, "CurrentUser");
            var method = pdType.GetMethod("Unprotect", new Type[] { typeof(byte[]), typeof(byte[]), scopeType });
            if (method == null)
                return false;

            byte[] cipherBytes = Convert.FromBase64String(storedText.Substring(DpapiSecretPrefix.Length).Trim());
            byte[] plainBytes = (byte[])method.Invoke(null, new object[] { cipherBytes, null, currentUserScope });
            if (plainBytes == null)
                return false;

            plainText = new UTF8Encoding(false).GetString(plainBytes);
            return true;
        }
        catch
        {
            return false;
        }
    }

    protected string ReadSecretFile(string fileName)
    {
        try
        {
            string safeName = Path.GetFileName(fileName ?? "");
            if (string.IsNullOrEmpty(safeName)) return "";
            string path = Path.Combine(GetDataDirectory(), safeName);
            if (!File.Exists(path)) return "";
            string raw = StripControlChars(File.ReadAllText(path, Encoding.UTF8)).Trim();
            if (raw.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
            {
                return TryUnprotectSecretDpapi(raw, out string decrypted)
                    ? StripControlChars(decrypted).Trim()
                    : "";
            }
            if (!string.IsNullOrEmpty(raw))
            {
                // Auto-migrate legacy plaintext secret file to Windows DPAPI (best-effort)
                try { SaveSecretFile(safeName, raw); } catch { }
            }
            return raw;
        }
        catch
        {
            return "";
        }
    }

    protected bool SaveSecretFile(string fileName, string secretValue)
    {
        try
        {
            string safeName = Path.GetFileName(fileName ?? "");
            if (string.IsNullOrEmpty(safeName)) return false;
            string dataDir = GetDataDirectory();
            Directory.CreateDirectory(dataDir);
            string path = Path.Combine(dataDir, safeName);
            string cleaned = StripControlChars(secretValue ?? "").Trim();
            if (string.IsNullOrEmpty(cleaned))
            {
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            if (!TryProtectSecretDpapi(cleaned, out string toWrite) || string.IsNullOrEmpty(toWrite) || !toWrite.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
            {
                CPH.LogWarn($"{LogTag} DPAPI nicht verfügbar - Secret wurde NICHT gespeichert (kein Klartext-Fallback).");
                return false;
            }
            string tmpPath = path + ".tmp";
            File.WriteAllText(tmpPath, toWrite, new UTF8Encoding(false));
            if (File.Exists(path))
                File.Replace(tmpPath, path, null);
            else
                File.Move(tmpPath, path);
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Failed to save secret file: {SanitizeLogText(ex.Message)}");
            return false;
        }
    }

    private string ReadStreamElementsJwtFileOnly()
    {
        return ReadSecretFile(StreamElementsJwtFileName);
    }

    private string GetStreamElementsJwt()
    {
        string fileJwt = ReadStreamElementsJwtFileOnly();
        if (!string.IsNullOrEmpty(fileJwt))
            return fileJwt;

        // Fallback to legacy v2.5.1 argument/global if user hasn't saved via GUI yet
        return ReadLegacyString("heistStreamElementsJwt", "").Trim();
    }

    private void SaveStreamElementsJwt(string jwt)
    {
        SaveSecretFile(StreamElementsJwtFileName, jwt);
    }

    private bool HasLegacySettings()
    {
        string[] legacyKeys = new string[]
        {
            "heistPointsSystem", "heistPointsVariable", "heistDefaultPoints",
            "heistMinBet", "heistMaxBet", "heistMinParticipants", "heistWinMultiplier",
            "heistJoinTime", "heistCooldown",
            "heistChanceBroadcaster", "heistChanceMod", "heistChanceVip", "heistChanceUser",
            "heistStreamElementsChannelId", "heistStreamElementsJwt",
            "heistPointsApiTimeoutMs", "heistWordPoints"
        };

        for (int i = 0; i < legacyKeys.Length; i++)
        {
            if (!string.IsNullOrEmpty(GetArgString(legacyKeys[i])) ||
                !string.IsNullOrEmpty(GetGlobalStringRaw(legacyKeys[i])))
            {
                return true;
            }
        }

        for (int i = 0; i < MessageKeys.Length; i++)
        {
            string key = MessageKeys[i];
            if (!string.IsNullOrEmpty(GetArgString(key)))
                return true;

            string globalMsg = GetGlobalStringRaw(key);
            if (!string.IsNullOrEmpty(globalMsg) && !IsBuiltInDefaultMessage(key, globalMsg))
                return true;
        }

        return false;
    }

    private bool IsBuiltInDefaultMessage(string key, string value)
    {
        if (string.IsNullOrEmpty(value))
            return true;

        string[] langs = new string[] { "de", "en", "fr", "es", "it", "pt", "pl", "nl" };
        for (int i = 0; i < langs.Length; i++)
        {
            if (string.Equals(value, GetBuiltInMessage(key, langs[i]), StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private string AbortLobbyAndRefundInternal()
    {
        bool wasActive = CPH.GetGlobalVar<bool>(VarHeistActive, false);
        bool wasExecuting = CPH.GetGlobalVar<bool>(VarHeistExecuting, false);
        HeistAbortRequested = true;
        StopBgmAudio();

        string pointsVariable = GetConfigString("heistPointsVariable", "points");
        string joinTimerId = GetConfigString("heistJoinTimerId", "").Trim();
        string lang = GetStoredLanguageFast();
        string pointsWord = Msg("heistWordPoints", lang);
        StopTimer(joinTimerId, DefaultJoinTimerName);

        Dictionary<string, HeistParticipant> participants;
        lock (StateLock)
        {
            participants = LoadParticipants();
        }

        int refunded = 0;
        long totalRefunded = 0;
        foreach (var p in participants.Values)
        {
            if (p == null || p.Bet <= 0)
                continue;
            if (AddUserPoints(p.UserId, p.UserName, pointsVariable, p.Bet))
            {
                refunded++;
                totalRefunded = SafeAdd(totalRefunded, p.Bet);
            }
        }

        ClearLobbyState();
        CPH.SetGlobalVar(VarHeistExecuting, false, false);

        if (wasActive || wasExecuting || refunded > 0)
        {
            PlayConfiguredSfx("heistSoundAbort");
            string chatAbortMsg = (lang == "en")
                ? $"🛑 The ongoing bank heist was cancelled by the streamer! All bets ({totalRefunded} {pointsWord}) have been refunded."
                : $"🛑 Der laufende Bankraub wurde vom Streamer abgebrochen! Alle Einsätze ({totalRefunded} {pointsWord}) wurden erstattet.";
            SafeSendMessage(chatAbortMsg);
            return $"Lobby abgebrochen & im Chat gemeldet. {refunded} Spieler erstattet ({totalRefunded} {pointsWord}).";
        }

        return "Keine aktive Lobby vorhanden.";
    }

    private void GetLiveStatusInfo(out string badgeText, out string stateCode, out string detailsText)
    {
        bool isExecuting = CPH.GetGlobalVar<bool>(VarHeistExecuting, false);
        bool isLobbyActive = CPH.GetGlobalVar<bool>(VarHeistActive, false);
        int joinTimeSec = Math.Max(1, GetConfigInt("heistJoinTime", 120));
        int cooldownSec = Math.Max(0, GetConfigInt("heistCooldown", 600));
        string pointsWord = Msg("heistWordPoints", GetStoredLanguageFast());

        if (isExecuting)
        {
            var participants = LoadParticipants();
            long totalBet = 0;
            foreach (var p in participants.Values)
                if (p != null) totalBet = SafeAdd(totalBet, p.Bet);

            badgeText = "RAUB DURCHFÜHRUNG";
            stateCode = "executing";
            detailsText = $"Die Crew ist gerade in der Bank!\nTeilnehmer: {participants.Count} Spieler  •  Gesamtpott: {totalBet} {pointsWord}";
            return;
        }

        if (isLobbyActive)
        {
            var participants = LoadParticipants();
            long totalBet = 0;
            foreach (var p in participants.Values)
                if (p != null) totalBet = SafeAdd(totalBet, p.Bet);

            int remainingSec = joinTimeSec;
            string rawIsoTime = CPH.GetGlobalVar<string>(VarStartTimeIso, false);
            if (TryParseIsoUtc(rawIsoTime, out DateTime startTimeUtc))
            {
                int elapsed = (int)(GetUtcNow() - startTimeUtc).TotalSeconds;
                remainingSec = Math.Max(0, joinTimeSec - elapsed);
            }

            badgeText = "RAUB AKTIV";
            stateCode = "active";
            detailsText = $"Beitrittsphase läuft  •  Restzeit: {remainingSec}s\nTeilnehmer: {participants.Count} Spieler  •  Gesamtpott: {totalBet} {pointsWord}";
            return;
        }

        if (TryGetRemainingCooldown(cooldownSec, out int remaining))
        {
            badgeText = "COOLDOWN";
            stateCode = "cooldown";
            detailsText = $"Die Bank ist aktuell gesperrt.\nVerbleibender Cooldown: {remaining} Sekunden";
            return;
        }

        badgeText = "BEREIT";
        stateCode = "ready";
        detailsText = "Keine aktive Lobby  •  Bereit für den nächsten Raubzug!\nTeilnehmer: 0 Spieler  •  Cooldown: Inaktiv";
    }

    private ImageSource CreateVaultWindowIcon()
    {
        try
        {
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                // Vault body (dark slate with Twitch purple border)
                var bodyBrush = new SolidColorBrush(Color.FromRgb(28, 28, 38));
                var purplePen = new Pen(new SolidColorBrush(Color.FromRgb(145, 70, 255)), 2.2);
                dc.DrawRoundedRectangle(bodyBrush, purplePen, new Rect(2, 2, 28, 28), 5, 5);

                // Inner vault door frame
                var innerPen = new Pen(new SolidColorBrush(Color.FromRgb(72, 72, 98)), 1.2);
                dc.DrawRoundedRectangle(null, innerPen, new Rect(5.5, 5.5, 21, 21), 3, 3);

                // Golden vault wheel & spokes
                var goldBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                var goldPen = new Pen(goldBrush, 2.0);
                dc.DrawEllipse(null, goldPen, new Point(16, 16), 6.2, 6.2);
                dc.DrawLine(goldPen, new Point(16, 10.2), new Point(16, 21.8));
                dc.DrawLine(goldPen, new Point(10.2, 16), new Point(21.8, 16));
                dc.DrawEllipse(goldBrush, null, new Point(16, 16), 2.2, 2.2);
            }

            var bmp = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private void OpenDirectoryInExplorer(string dirPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dirPath))
                return;
            Directory.CreateDirectory(dirPath);
            Process.Start(new ProcessStartInfo
            {
                FileName = dirPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[Bankheist] Could not open directory: {SanitizeLogText(ex.Message)}");
        }
    }

    // =========================================================================
    // NATIVE DARK-MODE SETTINGS GUI (WINFORMS ON STA THREAD)
    // =========================================================================
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private void TryEnableDarkTitleBar(IntPtr handle)
    {
        try
        {
            if (handle == IntPtr.Zero) return;
            int useDark = 1;
            // Windows 10 20H1+ & Windows 11 (attr 20), fallback Windows 10 1809-1909 (attr 19)
            if (DwmSetWindowAttribute(handle, 20, ref useDark, sizeof(int)) != 0)
                DwmSetWindowAttribute(handle, 19, ref useDark, sizeof(int));
        }
        catch { }
    }

    private void RunSettingsGuiThread()
    {
        try
        {
            Window win = BuildSettingsWindow();
            lock (UiLock)
            {
                ActiveSettingsWindow = win;
            }

            win.Closed += delegate
            {
                lock (UiLock)
                {
                    if (ActiveSettingsWindow == win)
                        ActiveSettingsWindow = null;
                }
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            };

            win.Show();
            Dispatcher.Run();
        }
        catch (Exception ex)
        {
            CPH.LogError($"[Bankheist] WPF Settings GUI error: {SanitizeLogText(ex.Message)}");
        }
    }

    private class ChangelogEntry
    {
        public string Badge { get; set; }
        public string RefCode { get; set; }
        public string DateText { get; set; }
        public string Title { get; set; }
        public string Details { get; set; }
        public string Url { get; set; }
    }

    private List<ChangelogEntry> FetchRepositoryChangelog(string mode, out string errorMsg)
    {
        errorMsg = "";
        var items = new List<ChangelogEntry>();
        bool isDev = string.Equals(mode, "dev", StringComparison.OrdinalIgnoreCase);
        string apiUrl = isDev ? GitHubDevCommitsListUrl : GitHubReleasesListUrl;

        try
        {
            string json = HttpGetBounded(apiUrl, "api.github.com", "application/vnd.github+json", UpdateCheckTimeoutMs, MaxChangelogJsonBytes);
            JArray arr = JArray.Parse(json);

            for (int i = 0; i < arr.Count; i++)
            {
                JObject obj = arr[i] as JObject;
                if (obj == null)
                    continue;

                if (isDev)
                {
                    string sha = (obj["sha"] != null ? obj["sha"].ToString() : "").Trim();
                    string shortSha = sha.Length >= 7 ? sha.Substring(0, 7) : sha;
                    string htmlUrl = (obj["html_url"] != null ? obj["html_url"].ToString() : "").Trim();
                    if (string.IsNullOrEmpty(htmlUrl))
                        htmlUrl = GitHubDevCommitsWebUrl;

                    JObject commitObj = obj["commit"] as JObject;
                    string rawMsg = commitObj != null && commitObj["message"] != null ? commitObj["message"].ToString() : "";
                    string dateRaw = "";
                    if (commitObj != null)
                    {
                        JObject authorObj = commitObj["author"] as JObject;
                        if (authorObj != null && authorObj["date"] != null)
                            dateRaw = authorObj["date"].ToString();
                    }

                    string[] lines = rawMsg.Replace("\r\n", "\n").Split('\n');
                    string title = lines.Length > 0 ? lines[0].Trim() : "(ohne Nachricht)";
                    StringBuilder detailSb = new StringBuilder();
                    for (int l = 1; l < lines.Length; l++)
                    {
                        string ln = lines[l].Trim();
                        if (ln.Length == 0) continue;
                        if (detailSb.Length > 0) detailSb.Append("\n");
                        detailSb.Append(ln);
                        if (detailSb.Length >= 280) break;
                    }

                    string badge = "COMMIT";
                    string lowerTitle = title.ToLowerInvariant();
                    if (lowerTitle.StartsWith("fix")) badge = "FIX";
                    else if (lowerTitle.StartsWith("feat")) badge = "FEAT";
                    else if (lowerTitle.StartsWith("refactor") || lowerTitle.StartsWith("perf")) badge = "IMPROVE";
                    else if (lowerTitle.StartsWith("docs")) badge = "DOCS";
                    else if (lowerTitle.StartsWith("chore")) badge = "CHORE";

                    items.Add(new ChangelogEntry
                    {
                        Badge = badge,
                        RefCode = shortSha,
                        DateText = FormatIsoLocalShort(dateRaw),
                        Title = title,
                        Details = detailSb.ToString(),
                        Url = htmlUrl
                    });
                }
                else
                {
                    bool isDraft = obj["draft"] != null && obj["draft"].Value<bool>();
                    if (isDraft) continue;

                    string tag = (obj["tag_name"] != null ? obj["tag_name"].ToString() : "").Trim();
                    string name = (obj["name"] != null ? obj["name"].ToString() : "").Trim();
                    if (string.IsNullOrEmpty(name)) name = tag;
                    string published = obj["published_at"] != null ? obj["published_at"].ToString() : "";
                    string body = (obj["body"] != null ? obj["body"].ToString() : "").Replace("\r\n", "\n").Trim();
                    if (body.Length > 420)
                        body = body.Substring(0, 417).TrimEnd() + "...";
                    string htmlUrl = (obj["html_url"] != null ? obj["html_url"].ToString() : "").Trim();
                    if (string.IsNullOrEmpty(htmlUrl))
                        htmlUrl = GitHubReleasesWebUrl;

                    items.Add(new ChangelogEntry
                    {
                        Badge = "RELEASE",
                        RefCode = tag,
                        DateText = FormatIsoLocalShort(published),
                        Title = name,
                        Details = body,
                        Url = htmlUrl
                    });
                }
            }
        }
        catch (Exception ex)
        {
            errorMsg = SanitizeLogText(ex.Message);
            CPH.LogWarn($"[Bankheist] Changelog fetch failed ({mode}): {errorMsg}");
        }

        return items;
    }

    private string FormatIsoLocalShort(string isoUtc)
    {
        if (string.IsNullOrEmpty(isoUtc))
            return "";
        DateTime parsed;
        if (DateTime.TryParse(isoUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed))
            return parsed.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
        return isoUtc;
    }

    private class PluginVarDescriptor
    {
        public string Key { get; set; }
        public string Category { get; set; }
        public string Type { get; set; } // "int", "long", "bool", "string"
        public string DefaultValue { get; set; }
        public string Description { get; set; }
        public bool Persisted { get; set; }

        public PluginVarDescriptor(string key, string category, string type, string defaultValue, string description, bool persisted = true)
        {
            Key = key;
            Category = category;
            Type = type;
            DefaultValue = defaultValue;
            Description = description;
            Persisted = persisted;
        }
    }

    private PluginVarDescriptor[] GetKnownPluginVariables()
    {
        return new PluginVarDescriptor[]
        {
            new PluginVarDescriptor(VarHeistActive, "Live-Heist (Runtime)", "bool", "false", "Bankheist aktuell im Anmelde-/Laufzustand (nicht persistent)", false),
            new PluginVarDescriptor(VarHeistExecuting, "Live-Heist (Runtime)", "bool", "false", "Bankheist wird gerade ausgewertet (nicht persistent)", false),
            new PluginVarDescriptor(VarCooldownActive, "Live-Heist (Runtime)", "bool", "false", "Heist-Cooldown aktuell aktiv (nicht persistent)", false),
            new PluginVarDescriptor(VarParticipants, "Live-Heist (Runtime)", "string", "[]", "Aktuelle Teilnehmerliste als JSON (nicht persistent)", false),
            new PluginVarDescriptor(VarStartTimeIso, "Live-Heist (Runtime)", "string", "", "Startzeitpunkt des laufenden Heists (ISO-8601 UTC, nicht persistent)", false),
            new PluginVarDescriptor(VarUsedCommand, "Live-Heist (Runtime)", "string", "", "Verwendeter Start-Befehl der laufenden Runde (nicht persistent)", false),
            new PluginVarDescriptor(VarLastRunIso, "Verlauf & Sprache", "string", "", "Zeitpunkt des zuletzt durchgeführten Bankheists (ISO-8601 UTC)"),
            new PluginVarDescriptor(VarLanguage, "Verlauf & Sprache", "string", "de", "Gespeicherte Sprache (Sync)"),
            new PluginVarDescriptor(VarWordPoints, "Verlauf & Sprache", "string", "", "Benutzerdefinierte Punkte-Bezeichnung"),
            new PluginVarDescriptor(VarScriptVersion, "Updater & System", "string", ScriptVersion, "Installierte Script-Version"),
            new PluginVarDescriptor(VarLatestVersion, "Updater & System", "string", "", "Zuletzt ermittelte Zielversion"),
            new PluginVarDescriptor(VarUpdateAvailable, "Updater & System", "string", "false", "Update verfügbar (true / false)"),
            new PluginVarDescriptor(VarUpdateChannel, "Updater & System", "string", DefaultUpdateChannel, "Aktiver Update-Kanal (stable / dev)"),
            new PluginVarDescriptor(VarInstalledDevSha, "Updater & System", "string", "", "Installierter Dev-Commit-SHA"),
            new PluginVarDescriptor(VarLatestDevSha, "Updater & System", "string", "", "Aktuellster Dev-Commit-SHA auf GitHub"),
            new PluginVarDescriptor(VarLastUpdateCheckIso, "Updater & System", "string", "", "Letzte Update-Prüfung (ISO-8601 UTC)"),
            new PluginVarDescriptor(VarLastManualUpdateIso, "Updater & System", "string", "", "Letzte manuelle Update-Prüfung")
        };
    }

    private string ReadLivePluginVariable(string key, string type, bool persisted)
    {
        if (string.IsNullOrWhiteSpace(key)) return "";
        try
        {
            if (string.Equals(type, "int", StringComparison.OrdinalIgnoreCase))
                return CPH.GetGlobalVar<int>(key, persisted).ToString(CultureInfo.InvariantCulture);
            if (string.Equals(type, "long", StringComparison.OrdinalIgnoreCase))
                return CPH.GetGlobalVar<long>(key, persisted).ToString(CultureInfo.InvariantCulture);
            if (string.Equals(type, "bool", StringComparison.OrdinalIgnoreCase))
                return CPH.GetGlobalVar<bool>(key, persisted) ? "true" : "false";
            object rawObj = CPH.GetGlobalVar<object>(key, persisted);
            return rawObj != null ? rawObj.ToString() : "";
        }
        catch
        {
            return "";
        }
    }

    private bool WriteLivePluginVariable(string key, string type, string rawValue, bool persisted, out string error)
    {
        error = "";
        if (string.IsNullOrWhiteSpace(key))
        {
            error = "Variablenname darf nicht leer sein.";
            return false;
        }
        string cleanKey = key.Trim();
        try
        {
            if (string.Equals(type, "int", StringComparison.OrdinalIgnoreCase))
            {
                int parsedInt;
                if (!int.TryParse((rawValue ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt))
                {
                    error = "Ungültige Ganzzahl für '" + cleanKey + "'.";
                    return false;
                }
                CPH.SetGlobalVar(cleanKey, parsedInt, persisted);
                return true;
            }
            if (string.Equals(type, "long", StringComparison.OrdinalIgnoreCase))
            {
                long parsedLong;
                if (!long.TryParse((rawValue ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedLong))
                {
                    error = "Ungültige Ganzzahl (long) für '" + cleanKey + "'.";
                    return false;
                }
                CPH.SetGlobalVar(cleanKey, parsedLong, persisted);
                return true;
            }
            if (string.Equals(type, "bool", StringComparison.OrdinalIgnoreCase))
            {
                string trimmed = (rawValue ?? "").Trim();
                bool parsedBool = string.Equals(trimmed, "true", StringComparison.OrdinalIgnoreCase) ||
                                  trimmed == "1" ||
                                  string.Equals(trimmed, "yes", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(trimmed, "on", StringComparison.OrdinalIgnoreCase);
                CPH.SetGlobalVar(cleanKey, parsedBool, persisted);
                return true;
            }
            CPH.SetGlobalVar(cleanKey, rawValue ?? "", persisted);
            return true;
        }
        catch (Exception ex)
        {
            error = SanitizeLogText(ex.Message);
            return false;
        }
    }

    private string BuildSettingsXaml()
    {
        return @"<Window xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
        xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
        Title=""Bankheist Settings""
        Width=""1040"" Height=""680"" MinWidth=""980"" MinHeight=""640""
        WindowStartupLocation=""CenterScreen""
        Background=""#1C1C23"" Foreground=""#F0F0F8"" FontFamily=""Segoe UI"" FontSize=""13"">
  <Window.Resources>
    <SolidColorBrush x:Key=""BgWindow"" Color=""#1C1C23""/>
    <SolidColorBrush x:Key=""BgBar"" Color=""#16161C""/>
    <SolidColorBrush x:Key=""BgNav"" Color=""#191920""/>
    <SolidColorBrush x:Key=""BgCard"" Color=""#23232D""/>
    <SolidColorBrush x:Key=""BgInput"" Color=""#17171E""/>
    <SolidColorBrush x:Key=""BorderSubtle"" Color=""#323242""/>
    <SolidColorBrush x:Key=""BorderInput"" Color=""#3A3A4C""/>
    <SolidColorBrush x:Key=""AccentPurple"" Color=""#9146FF""/>
    <SolidColorBrush x:Key=""AccentPurpleHover"" Color=""#A970FF""/>
    <SolidColorBrush x:Key=""TextPrimary"" Color=""#F0F0F8""/>
    <SolidColorBrush x:Key=""TextMuted"" Color=""#9A9AB0""/>

    <Style x:Key=""CardStyle"" TargetType=""Border"">
      <Setter Property=""Background"" Value=""{StaticResource BgCard}""/>
      <Setter Property=""BorderBrush"" Value=""{StaticResource BorderSubtle}""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""CornerRadius"" Value=""8""/>
      <Setter Property=""Padding"" Value=""16,14""/>
    </Style>

    <Style x:Key=""CardTitleStyle"" TargetType=""TextBlock"">
      <Setter Property=""Foreground"" Value=""#D7C2FF""/>
      <Setter Property=""FontWeight"" Value=""Bold""/>
      <Setter Property=""FontSize"" Value=""12.5""/>
      <Setter Property=""Margin"" Value=""0,0,0,8""/>
    </Style>

    <Style x:Key=""HintStyle"" TargetType=""TextBlock"">
      <Setter Property=""Foreground"" Value=""{StaticResource TextMuted}""/>
      <Setter Property=""FontSize"" Value=""11""/>
      <Setter Property=""TextWrapping"" Value=""Wrap""/>
    </Style>

    <Style x:Key=""DarkTextBox"" TargetType=""TextBox"">
      <Setter Property=""Background"" Value=""{StaticResource BgInput}""/>
      <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
      <Setter Property=""CaretBrush"" Value=""#A970FF""/>
      <Setter Property=""BorderBrush"" Value=""{StaticResource BorderInput}""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""Padding"" Value=""8,5""/>
      <Setter Property=""VerticalContentAlignment"" Value=""Center""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""TextBox"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""5"">
              <ScrollViewer x:Name=""PART_ContentHost"" Margin=""0""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsFocused"" Value=""True"">
                <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#9146FF""/>
              </Trigger>
              <Trigger Property=""IsEnabled"" Value=""False"">
                <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.45""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""DarkPasswordBox"" TargetType=""PasswordBox"">
      <Setter Property=""Background"" Value=""{StaticResource BgInput}""/>
      <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
      <Setter Property=""CaretBrush"" Value=""#A970FF""/>
      <Setter Property=""BorderBrush"" Value=""{StaticResource BorderInput}""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""Padding"" Value=""8,5""/>
      <Setter Property=""VerticalContentAlignment"" Value=""Center""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""PasswordBox"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""5"">
              <ScrollViewer x:Name=""PART_ContentHost"" Margin=""0""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsFocused"" Value=""True"">
                <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#9146FF""/>
              </Trigger>
              <Trigger Property=""IsEnabled"" Value=""False"">
                <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.45""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""DarkButton"" TargetType=""Button"">
      <Setter Property=""Background"" Value=""#272733""/>
      <Setter Property=""Foreground"" Value=""#E8E8F4""/>
      <Setter Property=""BorderBrush"" Value=""#3C3C4E""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""Padding"" Value=""14,7""/>
      <Setter Property=""FontWeight"" Value=""SemiBold""/>
      <Setter Property=""FontSize"" Value=""12.5""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Button"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#333344""/>
              </Trigger>
              <Trigger Property=""IsPressed"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.85""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""PrimaryButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
      <Setter Property=""Background"" Value=""#9146FF""/>
      <Setter Property=""BorderBrush"" Value=""#A970FF""/>
      <Setter Property=""Foreground"" Value=""#FFFFFF""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Button"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""1"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#A970FF""/>
              </Trigger>
              <Trigger Property=""IsPressed"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#772CE8""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""AmberButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
      <Setter Property=""Background"" Value=""#2E2414""/>
      <Setter Property=""BorderBrush"" Value=""#F59E0B""/>
      <Setter Property=""Foreground"" Value=""#FCD34D""/>
    </Style>

    <Style x:Key=""DangerButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
      <Setter Property=""Background"" Value=""#331A1D""/>
      <Setter Property=""BorderBrush"" Value=""#EF4444""/>
      <Setter Property=""Foreground"" Value=""#FCA5A5""/>
    </Style>

    <Style x:Key=""NavButton"" TargetType=""Button"">
      <Setter Property=""Background"" Value=""Transparent""/>
      <Setter Property=""Foreground"" Value=""#9A9AB0""/>
      <Setter Property=""BorderThickness"" Value=""0,0,0,2""/>
      <Setter Property=""BorderBrush"" Value=""Transparent""/>
      <Setter Property=""Padding"" Value=""16,10""/>
      <Setter Property=""FontSize"" Value=""13""/>
      <Setter Property=""FontWeight"" Value=""Medium""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Button"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#22222C""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""PurpleSlider"" TargetType=""Slider"">
      <Setter Property=""Minimum"" Value=""0""/>
      <Setter Property=""Maximum"" Value=""100""/>
      <Setter Property=""IsSnapToTickEnabled"" Value=""True""/>
      <Setter Property=""TickFrequency"" Value=""1""/>
      <Setter Property=""Height"" Value=""22""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Slider"">
            <Grid VerticalAlignment=""Center"">
              <Border Height=""8"" CornerRadius=""4"" Background=""#15151C"" BorderBrush=""#2E2E3D"" BorderThickness=""1""/>
              <Track x:Name=""PART_Track"">
                <Track.DecreaseRepeatButton>
                  <RepeatButton Command=""Slider.DecreaseLarge"" Focusable=""False"">
                    <RepeatButton.Template>
                      <ControlTemplate TargetType=""RepeatButton"">
                        <Border Height=""8"" CornerRadius=""4,0,0,4"">
                          <Border.Background>
                            <LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,0"">
                              <GradientStop Color=""#772CE8"" Offset=""0""/>
                              <GradientStop Color=""#A970FF"" Offset=""1""/>
                            </LinearGradientBrush>
                          </Border.Background>
                        </Border>
                      </ControlTemplate>
                    </RepeatButton.Template>
                  </RepeatButton>
                </Track.DecreaseRepeatButton>
                <Track.IncreaseRepeatButton>
                  <RepeatButton Command=""Slider.IncreaseLarge"" Focusable=""False"">
                    <RepeatButton.Template>
                      <ControlTemplate TargetType=""RepeatButton"">
                        <Border Height=""8"" Background=""Transparent""/>
                      </ControlTemplate>
                    </RepeatButton.Template>
                  </RepeatButton>
                </Track.IncreaseRepeatButton>
                <Track.Thumb>
                  <Thumb Width=""16"" Height=""16"">
                    <Thumb.Template>
                      <ControlTemplate TargetType=""Thumb"">
                        <Ellipse Fill=""#A970FF"" Stroke=""#FFFFFF"" StrokeThickness=""1.5""/>
                      </ControlTemplate>
                    </Thumb.Template>
                  </Thumb>
                </Track.Thumb>
              </Track>
            </Grid>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""DarkCheckBox"" TargetType=""CheckBox"">
      <Setter Property=""Foreground"" Value=""#E0E0F0""/>
      <Setter Property=""FontSize"" Value=""13""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""CheckBox"">
            <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
              <Border x:Name=""box"" Width=""17"" Height=""17"" CornerRadius=""4"" Background=""#16161D"" BorderBrush=""#52526B"" BorderThickness=""1.5"" Margin=""0,0,9,0"" VerticalAlignment=""Center"">
                <TextBlock x:Name=""chk"" Text=""✓"" Foreground=""#FFFFFF"" FontSize=""11"" FontWeight=""Bold"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" Visibility=""Collapsed""/>
              </Border>
              <ContentPresenter VerticalAlignment=""Center""/>
            </StackPanel>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsChecked"" Value=""True"">
                <Setter TargetName=""box"" Property=""Background"" Value=""#9146FF""/>
                <Setter TargetName=""box"" Property=""BorderBrush"" Value=""#A970FF""/>
                <Setter TargetName=""chk"" Property=""Visibility"" Value=""Visible""/>
              </Trigger>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""box"" Property=""BorderBrush"" Value=""#A970FF""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""DarkRadio"" TargetType=""RadioButton"">
      <Setter Property=""Foreground"" Value=""#F0F0F8""/>
      <Setter Property=""FontWeight"" Value=""SemiBold""/>
      <Setter Property=""FontSize"" Value=""13""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""RadioButton"">
            <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
              <Border x:Name=""outer"" Width=""16"" Height=""16"" CornerRadius=""8"" Background=""#16161D"" BorderBrush=""#6A6A84"" BorderThickness=""2"" Margin=""0,0,9,0"" VerticalAlignment=""Center"">
                <Ellipse x:Name=""dot"" Width=""7"" Height=""7"" Fill=""#A970FF"" Visibility=""Collapsed""/>
              </Border>
              <ContentPresenter VerticalAlignment=""Center""/>
            </StackPanel>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsChecked"" Value=""True"">
                <Setter TargetName=""outer"" Property=""BorderBrush"" Value=""#A970FF""/>
                <Setter TargetName=""dot"" Property=""Visibility"" Value=""Visible""/>
              </Trigger>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""outer"" Property=""BorderBrush"" Value=""#A970FF""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style TargetType=""ComboBoxItem"">
      <Setter Property=""Background"" Value=""#1C1C23""/>
      <Setter Property=""Foreground"" Value=""#F0F0F8""/>
      <Setter Property=""Padding"" Value=""10,6""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""ComboBoxItem"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsHighlighted"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#3A285C""/>
              </Trigger>
              <Trigger Property=""IsSelected"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#4D3182""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""DarkComboBox"" TargetType=""ComboBox"">
      <Setter Property=""Background"" Value=""#17171E""/>
      <Setter Property=""Foreground"" Value=""#F0F0F8""/>
      <Setter Property=""BorderBrush"" Value=""#3A3A4C""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""Padding"" Value=""10,5""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""ComboBox"">
            <Grid>
              <ToggleButton x:Name=""ToggleButton"" Focusable=""False"" IsChecked=""{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"" ClickMode=""Press"">
                <ToggleButton.Template>
                  <ControlTemplate TargetType=""ToggleButton"">
                    <Border x:Name=""bd"" Background=""#17171E"" BorderBrush=""#3A3A4C"" BorderThickness=""1"" CornerRadius=""5"">
                      <Grid>
                        <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""28""/></Grid.ColumnDefinitions>
                        <TextBlock Grid.Column=""1"" Text=""▾"" Foreground=""#A8A8C0"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" FontSize=""12""/>
                      </Grid>
                    </Border>
                    <ControlTemplate.Triggers>
                      <Trigger Property=""IsMouseOver"" Value=""True"">
                        <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#9146FF""/>
                      </Trigger>
                      <Trigger Property=""IsChecked"" Value=""True"">
                        <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#9146FF""/>
                      </Trigger>
                    </ControlTemplate.Triggers>
                  </ControlTemplate>
                </ToggleButton.Template>
              </ToggleButton>
              <ContentPresenter IsHitTestVisible=""False"" Content=""{TemplateBinding SelectionBoxItem}"" ContentTemplate=""{TemplateBinding SelectionBoxItemTemplate}"" Margin=""10,0,28,0"" VerticalAlignment=""Center"" HorizontalAlignment=""Left""/>
              <Popup IsOpen=""{TemplateBinding IsDropDownOpen}"" Placement=""Bottom"" AllowsTransparency=""True"" Focusable=""False"" PopupAnimation=""Slide"">
                <Border MinWidth=""{TemplateBinding ActualWidth}"" MaxHeight=""240"" Background=""#1C1C23"" BorderBrush=""#52526B"" BorderThickness=""1"" CornerRadius=""6"" Margin=""0,2,0,0"" Padding=""2"">
                  <ScrollViewer VerticalScrollBarVisibility=""Auto"">
                    <ItemsPresenter/>
                  </ScrollViewer>
                </Border>
              </Popup>
            </Grid>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style TargetType=""ListBoxItem"">
      <Setter Property=""Foreground"" Value=""#D4D4E4""/>
      <Setter Property=""Padding"" Value=""8,5""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""ListBoxItem"">
            <Border x:Name=""bd"" Background=""Transparent"" CornerRadius=""4"" Padding=""{TemplateBinding Padding}"" Margin=""0,1"">
              <ContentPresenter/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#282836""/>
              </Trigger>
              <Trigger Property=""IsSelected"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#3A285C""/>
                <Setter Property=""Foreground"" Value=""#FFFFFF""/>
                <Setter Property=""FontWeight"" Value=""SemiBold""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style TargetType=""ScrollBar"">
      <Setter Property=""Width"" Value=""8""/>
      <Setter Property=""MinWidth"" Value=""8""/>
      <Setter Property=""Background"" Value=""#15151C""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""ScrollBar"">
            <Border Background=""#15151C"" CornerRadius=""4"" Margin=""2,0,0,0"">
              <Track x:Name=""PART_Track"" IsDirectionReversed=""True"">
                <Track.Thumb>
                  <Thumb>
                    <Thumb.Template>
                      <ControlTemplate TargetType=""Thumb"">
                        <Border x:Name=""thumbBd"" Background=""#3A3A4E"" CornerRadius=""4""/>
                        <ControlTemplate.Triggers>
                          <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""thumbBd"" Property=""Background"" Value=""#9146FF""/>
                          </Trigger>
                        </ControlTemplate.Triggers>
                      </ControlTemplate>
                    </Thumb.Template>
                  </Thumb>
                </Track.Thumb>
              </Track>
            </Border>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""GreenButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
      <Setter Property=""Background"" Value=""#143222""/>
      <Setter Property=""BorderBrush"" Value=""#22C55E""/>
      <Setter Property=""Foreground"" Value=""#86EFAC""/>
    </Style>
  </Window.Resources>

  <DockPanel LastChildFill=""True"">
    <!-- HEADER -->
    <Border DockPanel.Dock=""Top"" Background=""{StaticResource BgBar}"" BorderBrush=""{StaticResource BorderSubtle}"" BorderThickness=""0,0,0,1"" Padding=""18,10"">
      <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
        <TextBlock Tag=""i18n:header.title"" Text=""💰 Bankheist Settings"" FontSize=""15"" FontWeight=""Bold"" Foreground=""#F5F5FF"" VerticalAlignment=""Center""/>
        <Border Background=""#2E2248"" BorderBrush=""#6B3FA0"" BorderThickness=""1"" CornerRadius=""10"" Padding=""9,2"" Margin=""12,0,0,0"" VerticalAlignment=""Center"">
          <TextBlock x:Name=""TxtVerBadge"" Text=""v3.0.0-dev"" Foreground=""#C49BFF"" FontSize=""11"" FontWeight=""Bold""/>
        </Border>
        <Border x:Name=""BdChanBadge"" Background=""#3A2B12"" BorderBrush=""#B47409"" BorderThickness=""1"" CornerRadius=""10"" Padding=""9,2"" Margin=""8,0,0,0"" VerticalAlignment=""Center"">
          <TextBlock x:Name=""TxtChanBadge"" Text=""CHANNEL: DEV"" Foreground=""#FBBF24"" FontSize=""11"" FontWeight=""Bold""/>
        </Border>
      </StackPanel>
    </Border>

    <!-- NAV TABS -->
    <Border DockPanel.Dock=""Top"" Background=""{StaticResource BgNav}"" BorderBrush=""{StaticResource BorderSubtle}"" BorderThickness=""0,0,0,1"" Padding=""12,0"">
      <StackPanel Orientation=""Horizontal"">
        <Button x:Name=""NavBtn0"" Tag=""i18n:nav.tab0"" Content=""1. Gameplay &amp; Rollen"" Style=""{StaticResource NavButton}""/>
        <Button x:Name=""NavBtn1"" Tag=""i18n:nav.tab1"" Content=""2. Punktesystem"" Style=""{StaticResource NavButton}""/>
        <Button x:Name=""NavBtn2"" Tag=""i18n:nav.tab2"" Content=""3. Sprache &amp; Texte"" Style=""{StaticResource NavButton}""/>
        <Button x:Name=""NavBtn3"" Tag=""i18n:nav.tab3"" Content=""4. Update &amp; Kanal"" Style=""{StaticResource NavButton}""/>
        <Button x:Name=""NavBtn4"" Tag=""i18n:nav.tab4"" Content=""5. System &amp; Status"" Style=""{StaticResource NavButton}""/>
        <Button x:Name=""NavBtn5"" Tag=""i18n:nav.tab5"" Content=""6. Changelog"" Style=""{StaticResource NavButton}""/>
      </StackPanel>
    </Border>

    <!-- FOOTER -->
    <Border DockPanel.Dock=""Bottom"" Background=""{StaticResource BgBar}"" BorderBrush=""{StaticResource BorderSubtle}"" BorderThickness=""0,1,0,0"" Padding=""18,10"">
      <Grid>
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""Auto""/>
        </Grid.ColumnDefinitions>
        <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
          <Ellipse Width=""8"" Height=""8"" Fill=""#22C55E"" Margin=""0,0,8,0""/>
          <TextBlock x:Name=""TxtStatus"" Text=""settings.json geladen"" Foreground=""{StaticResource TextMuted}"" FontSize=""12"" VerticalAlignment=""Center""/>
        </StackPanel>
        <StackPanel Grid.Column=""1"" Orientation=""Horizontal"">
          <Button x:Name=""BtnDefaults"" Tag=""i18n:footer.defaults"" Content=""↺ Standardwerte"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0"" MinWidth=""125""/>
          <Button x:Name=""BtnCancel"" Tag=""i18n:footer.close"" Content=""Schließen"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0""/>
          <Button x:Name=""BtnSave"" Tag=""i18n:footer.save"" Content=""💾 Speichern"" Style=""{StaticResource PrimaryButton}"" MinWidth=""125""/>
        </StackPanel>
      </Grid>
    </Border>

    <!-- CONTENT AREA -->
    <Grid Margin=""18,16"">
      <!-- TAB 1: GAMEPLAY & ROLLEN -->
      <Grid x:Name=""TabPanel0"" Visibility=""Visible"">
        <Grid.RowDefinitions>
          <RowDefinition Height=""Auto""/>
          <RowDefinition Height=""12""/>
          <RowDefinition Height=""*""/>
        </Grid.RowDefinitions>

        <Border Grid.Row=""0"" Style=""{StaticResource CardStyle}"" Padding=""12,8"">
          <StackPanel Orientation=""Horizontal"">
            <Button x:Name=""Tab1SubBtn0"" Tag=""i18n:sub.general"" Content=""⚙️ Allgemein"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0"" Padding=""14,6""/>
            <Button x:Name=""Tab1SubBtn2"" Tag=""i18n:sub.sounds"" Content=""🔊 Sounds &amp; Audio"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0"" Padding=""14,6""/>
            <Button x:Name=""Tab1SubBtn1"" Tag=""i18n:sub.advanced"" Content=""🔧 Erweitert (Variablen)"" Style=""{StaticResource DarkButton}"" Padding=""14,6""/>
          </StackPanel>
        </Border>

        <!-- TAB 1 SUBMENÜ 0: ALLGEMEIN -->
        <Grid x:Name=""Tab1SubPanel0"" Grid.Row=""2"" Visibility=""Visible"">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""16""/>
          <ColumnDefinition Width=""*""/>
        </Grid.ColumnDefinitions>

        <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
          <ScrollViewer VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
          <StackPanel Margin=""0,0,4,0"">
            <TextBlock Tag=""i18n:t1.betsCard"" Text=""🎯 EINSÄTZE &amp; ZEITEN"" Style=""{StaticResource CardTitleStyle}""/>
            <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

            <Grid Margin=""0,0,0,10""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""120""/></Grid.ColumnDefinitions>
              <StackPanel><TextBlock Text=""Min. Einsatz (heistMinBet)""/><TextBlock Text=""Mindesteinsatz pro Spieler"" Style=""{StaticResource HintStyle}""/></StackPanel>
              <TextBox x:Name=""TxtMinBet"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
            </Grid>

            <Grid Margin=""0,0,0,10""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""120""/></Grid.ColumnDefinitions>
              <StackPanel><TextBlock Text=""Max. Einsatz (heistMaxBet)""/><TextBlock Text=""Höchsteinsatz (auch für !heist all)"" Style=""{StaticResource HintStyle}""/></StackPanel>
              <TextBox x:Name=""TxtMaxBet"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
            </Grid>

            <Grid Margin=""0,0,0,10""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""120""/></Grid.ColumnDefinitions>
              <StackPanel><TextBlock Text=""Min. Teilnehmer (heistMinParticipants)""/><TextBlock Text=""Darunter Abbruch + Rückerstattung"" Style=""{StaticResource HintStyle}""/></StackPanel>
              <TextBox x:Name=""TxtMinPart"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
            </Grid>

            <Grid Margin=""0,0,0,10""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""120""/></Grid.ColumnDefinitions>
              <StackPanel><TextBlock Text=""Gewinn-Multiplikator (heistWinMultiplier)""/><TextBlock Text=""Gesamtauszahlung = Einsatz × Faktor"" Style=""{StaticResource HintStyle}""/></StackPanel>
              <TextBox x:Name=""TxtMult"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
            </Grid>

            <Grid Margin=""0,0,0,10""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""120""/></Grid.ColumnDefinitions>
              <StackPanel><TextBlock Text=""Beitrittszeit in Sek. (heistJoinTime)""/><TextBlock Text=""Dauer der Lobby-Phase"" Style=""{StaticResource HintStyle}""/></StackPanel>
              <TextBox x:Name=""TxtJoinTime"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
            </Grid>

            <Grid Margin=""0,0,0,10""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""120""/></Grid.ColumnDefinitions>
              <StackPanel><TextBlock Text=""Raub-Dauer in Sek. (heistHeistDuration)""/><TextBlock Text=""Dauer der Heist-Phase inkl. BGM (0 = sofort)"" Style=""{StaticResource HintStyle}""/></StackPanel>
              <TextBox x:Name=""TxtHeistDuration"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
            </Grid>

            <Grid Margin=""0,0,0,10""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""120""/></Grid.ColumnDefinitions>
              <StackPanel><TextBlock Text=""Flucht-Dauer in Sek. (heistGetawayDuration)""/><TextBlock Text=""Dauer der Getaway-Phase inkl. BGM (0 = aus)"" Style=""{StaticResource HintStyle}""/></StackPanel>
              <TextBox x:Name=""TxtGetawayDuration"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
            </Grid>

            <Grid><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""120""/></Grid.ColumnDefinitions>
              <StackPanel><TextBlock Text=""Cooldown in Sek. (heistCooldown)""/><TextBlock Text=""Sperrzeit nach einem Raubzug (0 = aus)"" Style=""{StaticResource HintStyle}""/></StackPanel>
              <TextBox x:Name=""TxtCooldown"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
            </Grid>
          </StackPanel>
          </ScrollViewer>
        </Border>

        <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
          <DockPanel LastChildFill=""True"">
            <Border DockPanel.Dock=""Bottom"" Background=""#17171E"" BorderBrush=""#3E3E54"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12,9"" Margin=""0,10,0,0"">
              <TextBlock x:Name=""TxtCalcPreview"" Foreground=""#C4C4DC"" FontSize=""11.8"" TextWrapping=""Wrap"" LineHeight=""18""/>
            </Border>

            <ScrollViewer VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
            <StackPanel Margin=""0,0,4,0"">
              <TextBlock Tag=""i18n:t1.chancesCard"" Text=""🛡️ ÜBERLEBENSCHANCEN NACH ROLLE (0 – 100 %)"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

              <DockPanel Margin=""0,0,0,2""><TextBlock Text=""👑 Broadcaster (heistChanceBroadcaster)""/><TextBlock x:Name=""LblChanceBc"" DockPanel.Dock=""Right"" HorizontalAlignment=""Right"" Foreground=""#C49BFF"" FontWeight=""Bold"" FontFamily=""Consolas""/></DockPanel>
              <Slider x:Name=""SldChanceBc"" Style=""{StaticResource PurpleSlider}"" Margin=""0,0,0,10""/>

              <DockPanel Margin=""0,0,0,2""><TextBlock Text=""⚔️ Moderator (heistChanceMod)""/><TextBlock x:Name=""LblChanceMod"" DockPanel.Dock=""Right"" HorizontalAlignment=""Right"" Foreground=""#C49BFF"" FontWeight=""Bold"" FontFamily=""Consolas""/></DockPanel>
              <Slider x:Name=""SldChanceMod"" Style=""{StaticResource PurpleSlider}"" Margin=""0,0,0,10""/>

              <DockPanel Margin=""0,0,0,2""><TextBlock Text=""💎 VIP (heistChanceVip)""/><TextBlock x:Name=""LblChanceVip"" DockPanel.Dock=""Right"" HorizontalAlignment=""Right"" Foreground=""#C49BFF"" FontWeight=""Bold"" FontFamily=""Consolas""/></DockPanel>
              <Slider x:Name=""SldChanceVip"" Style=""{StaticResource PurpleSlider}"" Margin=""0,0,0,10""/>

              <DockPanel Margin=""0,0,0,2""><TextBlock Text=""👤 Zuschauer (heistChanceUser)""/><TextBlock x:Name=""LblChanceUser"" DockPanel.Dock=""Right"" HorizontalAlignment=""Right"" Foreground=""#C49BFF"" FontWeight=""Bold"" FontFamily=""Consolas""/></DockPanel>
              <Slider x:Name=""SldChanceUser"" Style=""{StaticResource PurpleSlider}"" Margin=""0,0,0,12""/>

              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>
              <TextBlock Tag=""i18n:t1.crewCard"" Text=""👥 CREW-BONUS (ÜBERLEBENSCHANCE)"" Style=""{StaticResource CardTitleStyle}"" Margin=""0,0,0,6""/>

              <DockPanel Margin=""0,0,0,2"">
                <TextBlock Text=""Bonus pro Stufe (0,00 % – 1,00 %)""/>
                <TextBlock x:Name=""LblBonusPerStep"" DockPanel.Dock=""Right"" HorizontalAlignment=""Right"" Foreground=""#86EFAC"" FontWeight=""Bold"" FontFamily=""Consolas""/>
              </DockPanel>
              <Grid Margin=""0,0,0,8"">
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""8""/><ColumnDefinition Width=""78""/></Grid.ColumnDefinitions>
                <Slider x:Name=""SldBonusPerStep"" Grid.Column=""0"" Style=""{StaticResource PurpleSlider}"" Minimum=""0"" Maximum=""1"" TickFrequency=""0.05"" IsSnapToTickEnabled=""False"" VerticalAlignment=""Center""/>
                <TextBox x:Name=""TxtBonusPerStep"" Grid.Column=""2"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right"" ToolTip=""Erhöhung in Prozentpunkten (0.00 bis 1.00)""/>
              </Grid>

              <Grid>
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""78""/></Grid.ColumnDefinitions>
                <StackPanel>
                  <TextBlock Text=""Pro X weitere Spieler (heistSurvivalBonusStepPlayers)""/>
                  <TextBlock Text=""Additiver Bonus je vollem X-Block (max. 100 %)"" Style=""{StaticResource HintStyle}""/>
                </StackPanel>
                <TextBox x:Name=""TxtBonusStepPlayers"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
              </Grid>
            </StackPanel>
            </ScrollViewer>
          </DockPanel>
        </Border>
      </Grid>
        <!-- TAB 1 SUBMENÜ 1: ERWEITERT (LIVE-VARIABLEN-EDITOR) -->
        <Grid x:Name=""Tab1SubPanel1"" Grid.Row=""2"" Visibility=""Collapsed"">
          <Grid.RowDefinitions>
            <RowDefinition Height=""Auto""/>
            <RowDefinition Height=""10""/>
            <RowDefinition Height=""*""/>
          </Grid.RowDefinitions>

          <Border Grid.Row=""0"" Style=""{StaticResource CardStyle}"" Padding=""12,8"">
            <Grid>
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width=""185""/>
                <ColumnDefinition Width=""8""/>
                <ColumnDefinition Width=""*""/>
                <ColumnDefinition Width=""8""/>
                <ColumnDefinition Width=""Auto""/>
              </Grid.ColumnDefinitions>
              <ComboBox x:Name=""CmbVarCat"" Grid.Column=""0"" Style=""{StaticResource DarkComboBox}""/>
              <TextBox x:Name=""TxtVarSearch"" Grid.Column=""2"" Tag=""tip:var.searchTip"" Style=""{StaticResource DarkTextBox}"" ToolTip=""Nach Variablenname oder Beschreibung filtern""/>
              <Button x:Name=""BtnVarReload"" Grid.Column=""4"" Tag=""i18n:var.reload"" Content=""🔄 Live laden"" Style=""{StaticResource PrimaryButton}"" Padding=""12,5""/>
            </Grid>
          </Border>

          <Grid Grid.Row=""2"">
            <Grid.ColumnDefinitions>
              <ColumnDefinition Width=""*""/>
              <ColumnDefinition Width=""14""/>
              <ColumnDefinition Width=""380""/>
            </Grid.ColumnDefinitions>

            <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"" Padding=""12,10"">
              <DockPanel LastChildFill=""True"">
                <TextBlock DockPanel.Dock=""Top"" Tag=""i18n:var.listTitle"" Text=""📋 STREAMER.BOT GLOBAL VARIABLES (LIVE)"" Style=""{StaticResource CardTitleStyle}""/>
                <ListBox x:Name=""ListPluginVars"" Background=""#16161D"" BorderBrush=""#323242"" Foreground=""#ECECF4"" FontFamily=""Consolas"" FontSize=""12""/>
              </DockPanel>
            </Border>

            <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"" Padding=""12,10"">
              <DockPanel LastChildFill=""False"">
                <StackPanel DockPanel.Dock=""Top"">
                  <TextBlock Tag=""i18n:var.editTitle"" Text=""✏️ WERT KORRIGIEREN / LIVE SETZEN"" Style=""{StaticResource CardTitleStyle}""/>
                  <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

                  <TextBlock x:Name=""TxtVarSelKey"" Text=""—"" FontFamily=""Consolas"" FontSize=""13.5"" FontWeight=""Bold"" Foreground=""#C49BFF""/>
                  <TextBlock x:Name=""TxtVarSelDesc"" Tag=""i18n:var.selectHint"" Text=""Wähle links eine Variable aus."" Style=""{StaticResource HintStyle}"" Margin=""0,2,0,10""/>

                  <!-- INT / LONG EDITOR -->
                  <StackPanel x:Name=""PnlVarEditInt"" Visibility=""Collapsed"" Margin=""0,0,0,10"">
                    <TextBlock Text=""Ganzzahl-Wert:"" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,4""/>
                    <TextBox x:Name=""TxtVarIntVal"" Style=""{StaticResource DarkTextBox}"" FontFamily=""Consolas"" FontSize=""13""/>
                    <WrapPanel Margin=""0,6,0,0"">
                      <Button x:Name=""BtnVarMinus10"" Content=""-10"" Style=""{StaticResource DarkButton}"" Padding=""8,3"" Margin=""0,0,5,0""/>
                      <Button x:Name=""BtnVarMinus1"" Content=""-1"" Style=""{StaticResource DarkButton}"" Padding=""8,3"" Margin=""0,0,5,0""/>
                      <Button x:Name=""BtnVarPlus1"" Content=""+1"" Style=""{StaticResource DarkButton}"" Padding=""8,3"" Margin=""0,0,5,0""/>
                      <Button x:Name=""BtnVarPlus10"" Content=""+10"" Style=""{StaticResource DarkButton}"" Padding=""8,3"" Margin=""0,0,5,0""/>
                      <Button x:Name=""BtnVarZero"" Content=""= 0"" Style=""{StaticResource DarkButton}"" Padding=""8,3""/>
                    </WrapPanel>
                  </StackPanel>

                  <!-- BOOL EDITOR -->
                  <StackPanel x:Name=""PnlVarEditBool"" Visibility=""Collapsed"" Margin=""0,0,0,10"">
                    <TextBlock Text=""Status (Boolean):"" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,6""/>
                    <Grid>
                      <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""8""/><ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                      <Button x:Name=""BtnVarBoolTrue"" Grid.Column=""0"" Content=""🟢 true"" Style=""{StaticResource GreenButton}"" Padding=""8,6""/>
                      <Button x:Name=""BtnVarBoolFalse"" Grid.Column=""2"" Content=""🔴 false"" Style=""{StaticResource DangerButton}"" Padding=""8,6""/>
                    </Grid>
                  </StackPanel>

                  <!-- STRING EDITOR -->
                  <StackPanel x:Name=""PnlVarEditStr"" Visibility=""Visible"" Margin=""0,0,0,10"">
                    <TextBlock Text=""Text-Wert:"" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,4""/>
                    <TextBox x:Name=""TxtVarStrVal"" Style=""{StaticResource DarkTextBox}"" FontFamily=""Consolas"" AcceptsReturn=""True"" TextWrapping=""Wrap"" Height=""66"" VerticalContentAlignment=""Top""/>
                  </StackPanel>

                  <Grid Margin=""0,2,0,0"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""6""/><ColumnDefinition Width=""Auto""/><ColumnDefinition Width=""6""/><ColumnDefinition Width=""Auto""/></Grid.ColumnDefinitions>
                    <Button x:Name=""BtnVarApply"" Grid.Column=""0"" Tag=""i18n:var.apply"" Content=""✅ Live setzen"" Style=""{StaticResource GreenButton}"" Padding=""10,6""/>
                    <Button x:Name=""BtnVarReset"" Grid.Column=""2"" Tag=""i18n:var.reset"" Content=""↺ Standard"" Style=""{StaticResource DarkButton}"" Padding=""10,6""/>
                    <Button x:Name=""BtnVarUnset"" Grid.Column=""4"" Content=""🗑️"" Style=""{StaticResource DangerButton}"" Padding=""10,6"" ToolTip=""Variable in Streamer.bot löschen (Unset)""/>
                  </Grid>
                </StackPanel>

                <!-- FREIE VARIABLE -->
                <Border DockPanel.Dock=""Bottom"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1"" CornerRadius=""6"" Padding=""10,8"">
                  <StackPanel>
                    <TextBlock Tag=""i18n:var.customTitle"" Text=""➕ Freie Global-Variable setzen"" FontWeight=""Bold"" FontSize=""11.5"" Foreground=""#C4C4DC"" Margin=""0,0,0,6""/>
                    <Grid Margin=""0,0,0,6"">
                      <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""6""/><ColumnDefinition Width=""82""/></Grid.ColumnDefinitions>
                      <TextBox x:Name=""TxtCustomVarKey"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontFamily=""Consolas"" ToolTip=""Variablenname (z. B. heist_custom)""/>
                      <ComboBox x:Name=""CmbCustomVarType"" Grid.Column=""2"" Style=""{StaticResource DarkComboBox}""/>
                    </Grid>
                    <Grid>
                      <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""6""/><ColumnDefinition Width=""Auto""/></Grid.ColumnDefinitions>
                      <TextBox x:Name=""TxtCustomVarVal"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontFamily=""Consolas""/>
                      <Button x:Name=""BtnCustomVarApply"" Grid.Column=""2"" Tag=""i18n:var.customSet"" Content=""Setzen"" Style=""{StaticResource PrimaryButton}"" Padding=""10,4""/>
                    </Grid>
                  </StackPanel>
                </Border>
              </DockPanel>
            </Border>
          </Grid>
        </Grid>

        <!-- TAB 1 SUBMENÜ 2: SOUNDS & AUDIO -->
        <Grid x:Name=""Tab1SubPanel2"" Grid.Row=""2"" Visibility=""Collapsed"">
          <Grid.RowDefinitions>
            <RowDefinition Height=""Auto""/>
            <RowDefinition Height=""12""/>
            <RowDefinition Height=""*""/>
          </Grid.RowDefinitions>

          <Border Grid.Row=""0"" Style=""{StaticResource CardStyle}"" Padding=""14,10"">
            <Grid>
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width=""Auto""/>
                <ColumnDefinition Width=""24""/>
                <ColumnDefinition Width=""*""/>
                <ColumnDefinition Width=""18""/>
                <ColumnDefinition Width=""*""/>
                <ColumnDefinition Width=""18""/>
                <ColumnDefinition Width=""Auto""/>
              </Grid.ColumnDefinitions>

              <CheckBox x:Name=""ChkSoundsEnabled"" Grid.Column=""0"" Tag=""i18n:t1.soundsEnabled"" Content=""🔊 Sounds aktiviert"" Style=""{StaticResource DarkCheckBox}"" VerticalAlignment=""Center""/>

              <StackPanel Grid.Column=""2"" VerticalAlignment=""Center"">
                <DockPanel Margin=""0,0,0,2""><TextBlock Tag=""i18n:t1.sfxVol"" Text=""🎬 SFX-Lautstärke"" FontSize=""12""/><TextBlock x:Name=""LblSfxVol"" DockPanel.Dock=""Right"" HorizontalAlignment=""Right"" Foreground=""#C49BFF"" FontWeight=""Bold"" FontFamily=""Consolas"" FontSize=""12""/></DockPanel>
                <Slider x:Name=""SldSfxVol"" Style=""{StaticResource PurpleSlider}""/>
              </StackPanel>

              <StackPanel Grid.Column=""4"" VerticalAlignment=""Center"">
                <DockPanel Margin=""0,0,0,2""><TextBlock Tag=""i18n:t1.bgmVol"" Text=""🎵 BGM-Lautstärke"" FontSize=""12""/><TextBlock x:Name=""LblBgmVol"" DockPanel.Dock=""Right"" HorizontalAlignment=""Right"" Foreground=""#86EFAC"" FontWeight=""Bold"" FontFamily=""Consolas"" FontSize=""12""/></DockPanel>
                <Slider x:Name=""SldBgmVol"" Style=""{StaticResource PurpleSlider}""/>
              </StackPanel>

              <Button x:Name=""BtnStopAllSounds"" Grid.Column=""6"" Tag=""i18n:t1.stopSounds"" Content=""⏹ Alle stoppen"" Style=""{StaticResource DangerButton}"" Padding=""12,6"" VerticalAlignment=""Center""/>
            </Grid>
          </Border>

          <Grid Grid.Row=""2"">
            <Grid.ColumnDefinitions>
              <ColumnDefinition Width=""*""/>
              <ColumnDefinition Width=""16""/>
              <ColumnDefinition Width=""*""/>
            </Grid.ColumnDefinitions>

            <!-- LINKE CARD: EVENT-SOUNDS (ONE-SHOT) -->
            <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
              <ScrollViewer VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
              <StackPanel Margin=""0,0,4,0"">
                <TextBlock Tag=""i18n:t1.sfxCard"" Text=""🎬 EVENT-SOUNDS (ONE-SHOT SFX)"" Style=""{StaticResource CardTitleStyle}""/>
                <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

                <TextBlock Text=""🚨 Start (Lobby gestartet)"" FontSize=""12"" Margin=""0,0,0,3""/>
                <Grid Margin=""0,0,0,9"">
                  <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""32""/></Grid.ColumnDefinitions>
                  <TextBox x:Name=""TxtSndStart"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontSize=""11.5""/>
                  <Button x:Name=""BtnBrowseSndStart"" Grid.Column=""2"" Content=""📁"" Style=""{StaticResource DarkButton}"" Padding=""0,4"" ToolTip=""Audiodatei auswählen""/>
                  <Button x:Name=""BtnTestSndStart"" Grid.Column=""4"" Content=""▶"" Style=""{StaticResource GreenButton}"" Padding=""0,4"" ToolTip=""Sound testen""/>
                  <Button x:Name=""BtnClearSndStart"" Grid.Column=""6"" Content=""✕"" Style=""{StaticResource DangerButton}"" Padding=""0,4"" ToolTip=""Pfad leeren""/>
                </Grid>

                <TextBlock Text=""🛑 Abort (Abbruch / zu wenig Spieler)"" FontSize=""12"" Margin=""0,0,0,3""/>
                <Grid Margin=""0,0,0,9"">
                  <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""32""/></Grid.ColumnDefinitions>
                  <TextBox x:Name=""TxtSndAbort"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontSize=""11.5""/>
                  <Button x:Name=""BtnBrowseSndAbort"" Grid.Column=""2"" Content=""📁"" Style=""{StaticResource DarkButton}"" Padding=""0,4"" ToolTip=""Audiodatei auswählen""/>
                  <Button x:Name=""BtnTestSndAbort"" Grid.Column=""4"" Content=""▶"" Style=""{StaticResource GreenButton}"" Padding=""0,4"" ToolTip=""Sound testen""/>
                  <Button x:Name=""BtnClearSndAbort"" Grid.Column=""6"" Content=""✕"" Style=""{StaticResource DangerButton}"" Padding=""0,4"" ToolTip=""Pfad leeren""/>
                </Grid>

                <TextBlock Text=""🏆 Successful (Alle entkommen)"" FontSize=""12"" Margin=""0,0,0,3""/>
                <Grid Margin=""0,0,0,9"">
                  <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""32""/></Grid.ColumnDefinitions>
                  <TextBox x:Name=""TxtSndSuccess"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontSize=""11.5""/>
                  <Button x:Name=""BtnBrowseSndSuccess"" Grid.Column=""2"" Content=""📁"" Style=""{StaticResource DarkButton}"" Padding=""0,4"" ToolTip=""Audiodatei auswählen""/>
                  <Button x:Name=""BtnTestSndSuccess"" Grid.Column=""4"" Content=""▶"" Style=""{StaticResource GreenButton}"" Padding=""0,4"" ToolTip=""Sound testen""/>
                  <Button x:Name=""BtnClearSndSuccess"" Grid.Column=""6"" Content=""✕"" Style=""{StaticResource DangerButton}"" Padding=""0,4"" ToolTip=""Pfad leeren""/>
                </Grid>

                <TextBlock Text=""⚠️ Partially Successful (Teilerfolg)"" FontSize=""12"" Margin=""0,0,0,3""/>
                <Grid Margin=""0,0,0,9"">
                  <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""32""/></Grid.ColumnDefinitions>
                  <TextBox x:Name=""TxtSndPartial"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontSize=""11.5""/>
                  <Button x:Name=""BtnBrowseSndPartial"" Grid.Column=""2"" Content=""📁"" Style=""{StaticResource DarkButton}"" Padding=""0,4"" ToolTip=""Audiodatei auswählen""/>
                  <Button x:Name=""BtnTestSndPartial"" Grid.Column=""4"" Content=""▶"" Style=""{StaticResource GreenButton}"" Padding=""0,4"" ToolTip=""Sound testen""/>
                  <Button x:Name=""BtnClearSndPartial"" Grid.Column=""6"" Content=""✕"" Style=""{StaticResource DangerButton}"" Padding=""0,4"" ToolTip=""Pfad leeren""/>
                </Grid>

                <TextBlock Text=""💀 Failed (Alle geschnappt)"" FontSize=""12"" Margin=""0,0,0,3""/>
                <Grid>
                  <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""32""/></Grid.ColumnDefinitions>
                  <TextBox x:Name=""TxtSndFailed"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontSize=""11.5""/>
                  <Button x:Name=""BtnBrowseSndFailed"" Grid.Column=""2"" Content=""📁"" Style=""{StaticResource DarkButton}"" Padding=""0,4"" ToolTip=""Audiodatei auswählen""/>
                  <Button x:Name=""BtnTestSndFailed"" Grid.Column=""4"" Content=""▶"" Style=""{StaticResource GreenButton}"" Padding=""0,4"" ToolTip=""Sound testen""/>
                  <Button x:Name=""BtnClearSndFailed"" Grid.Column=""6"" Content=""✕"" Style=""{StaticResource DangerButton}"" Padding=""0,4"" ToolTip=""Pfad leeren""/>
                </Grid>
              </StackPanel>
              </ScrollViewer>
            </Border>

            <!-- RECHTE CARD: HINTERGRUNDMUSIK (LOOP) -->
            <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
              <DockPanel LastChildFill=""False"">
                <StackPanel DockPanel.Dock=""Top"">
                  <TextBlock Tag=""i18n:t1.bgmCard"" Text=""🎵 HINTERGRUNDMUSIK (AUTO-LOOP BGM)"" Style=""{StaticResource CardTitleStyle}""/>
                  <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

                  <TextBlock Text=""⏳ Waiting for Start (Lobby-Wartezeit)"" FontSize=""12"" Margin=""0,0,0,3""/>
                  <Grid Margin=""0,0,0,11"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""32""/></Grid.ColumnDefinitions>
                    <TextBox x:Name=""TxtSndBgmWaiting"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontSize=""11.5""/>
                    <Button x:Name=""BtnBrowseSndBgmWaiting"" Grid.Column=""2"" Content=""📁"" Style=""{StaticResource DarkButton}"" Padding=""0,4"" ToolTip=""Audiodatei auswählen""/>
                    <Button x:Name=""BtnTestSndBgmWaiting"" Grid.Column=""4"" Content=""▶"" Style=""{StaticResource GreenButton}"" Padding=""0,4"" ToolTip=""Loop testen""/>
                    <Button x:Name=""BtnClearSndBgmWaiting"" Grid.Column=""6"" Content=""✕"" Style=""{StaticResource DangerButton}"" Padding=""0,4"" ToolTip=""Pfad leeren""/>
                  </Grid>

                  <TextBlock Text=""💰 While the Heist (Während des Raubs)"" FontSize=""12"" Margin=""0,0,0,3""/>
                  <Grid Margin=""0,0,0,11"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""32""/></Grid.ColumnDefinitions>
                    <TextBox x:Name=""TxtSndBgmHeist"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontSize=""11.5""/>
                    <Button x:Name=""BtnBrowseSndBgmHeist"" Grid.Column=""2"" Content=""📁"" Style=""{StaticResource DarkButton}"" Padding=""0,4"" ToolTip=""Audiodatei auswählen""/>
                    <Button x:Name=""BtnTestSndBgmHeist"" Grid.Column=""4"" Content=""▶"" Style=""{StaticResource GreenButton}"" Padding=""0,4"" ToolTip=""Loop testen""/>
                    <Button x:Name=""BtnClearSndBgmHeist"" Grid.Column=""6"" Content=""✕"" Style=""{StaticResource DangerButton}"" Padding=""0,4"" ToolTip=""Pfad leeren""/>
                  </Grid>

                  <TextBlock Text=""🚓 While Getaway (Während der Flucht)"" FontSize=""12"" Margin=""0,0,0,3""/>
                  <Grid Margin=""0,0,0,11"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""34""/><ColumnDefinition Width=""4""/><ColumnDefinition Width=""32""/></Grid.ColumnDefinitions>
                    <TextBox x:Name=""TxtSndBgmGetaway"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontSize=""11.5""/>
                    <Button x:Name=""BtnBrowseSndBgmGetaway"" Grid.Column=""2"" Content=""📁"" Style=""{StaticResource DarkButton}"" Padding=""0,4"" ToolTip=""Audiodatei auswählen""/>
                    <Button x:Name=""BtnTestSndBgmGetaway"" Grid.Column=""4"" Content=""▶"" Style=""{StaticResource GreenButton}"" Padding=""0,4"" ToolTip=""Loop testen""/>
                    <Button x:Name=""BtnClearSndBgmGetaway"" Grid.Column=""6"" Content=""✕"" Style=""{StaticResource DangerButton}"" Padding=""0,4"" ToolTip=""Pfad leeren""/>
                  </Grid>
                </StackPanel>

                <Border DockPanel.Dock=""Bottom"" Background=""#17171E"" BorderBrush=""#3E3E54"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12,10"">
                  <TextBlock Text=""💡 Hinweis zu den Phasen-Loops:&#10;• Unterstützte Formate: MP3, WAV, WMA, M4A, AAC.&#10;• BGM-Tracks loopen automatisch und stoppen sofort beim Phasenwechsel, Abbruch oder Ergebnis.&#10;• Stelle unter „⚙️ Allgemein“ die Raub-Dauer &amp; Flucht-Dauer (&gt; 0 Sek.) ein, damit Heist- &amp; Getaway-BGM voll ausgespielt werden."" Style=""{StaticResource HintStyle}"" LineHeight=""18""/>
                </Border>
              </DockPanel>
            </Border>
          </Grid>
        </Grid>
      </Grid>

      <!-- TAB 2: PUNKTESYSTEM -->
      <Grid x:Name=""TabPanel1"" Visibility=""Collapsed"">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""16""/>
          <ColumnDefinition Width=""*""/>
        </Grid.ColumnDefinitions>

        <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
          <StackPanel>
            <TextBlock Tag=""i18n:t2.providerCard"" Text=""🏦 PUNKTESYSTEM-ANBIETER"" Style=""{StaticResource CardTitleStyle}""/>
            <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

            <Border x:Name=""BdPtsSb"" Background=""#1B1B23"" BorderBrush=""#38384A"" BorderThickness=""1"" CornerRadius=""7"" Padding=""12,10"" Margin=""0,0,0,10"">
              <StackPanel>
                <RadioButton x:Name=""RbPtsSb"" GroupName=""PtsSys"" Content=""Streamer.bot (Lokal / User-Variable)"" Style=""{StaticResource DarkRadio}""/>
                <TextBlock Text=""Speichert Punkte direkt in Streamer.bot Persistent User Variables – keine externe API nötig."" Style=""{StaticResource HintStyle}"" Margin=""25,4,0,0""/>
              </StackPanel>
            </Border>

            <Border x:Name=""BdPtsSe"" Background=""#1B1B23"" BorderBrush=""#38384A"" BorderThickness=""1"" CornerRadius=""7"" Padding=""12,10"" Margin=""0,0,0,16"">
              <StackPanel>
                <RadioButton x:Name=""RbPtsSe"" GroupName=""PtsSys"" Content=""StreamElements (Loyalty API)"" Style=""{StaticResource DarkRadio}""/>
                <TextBlock Text=""Verbindet sich per Channel-ID &amp; JWT-Token mit dem StreamElements-Punktesystem."" Style=""{StaticResource HintStyle}"" Margin=""25,4,0,0""/>
              </StackPanel>
            </Border>

            <Grid Margin=""0,0,0,12""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""180""/></Grid.ColumnDefinitions>
              <StackPanel><TextBlock Text=""Währungsname (heistWordPoints)""/><TextBlock Text=""Leer = Sprach-Standard (Punkte / Points)"" Style=""{StaticResource HintStyle}""/></StackPanel>
              <TextBox x:Name=""TxtWordPoints"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}""/>
            </Grid>

            <Grid><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""120""/></Grid.ColumnDefinitions>
              <StackPanel><TextBlock Text=""API-Timeout in ms""/><TextBlock Text=""Zeitlimit für StreamElements-Anfragen"" Style=""{StaticResource HintStyle}""/></StackPanel>
              <TextBox x:Name=""TxtApiTimeout"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
            </Grid>
          </StackPanel>
        </Border>

        <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
          <DockPanel LastChildFill=""False"">
            <StackPanel DockPanel.Dock=""Top"">
              <TextBlock Tag=""i18n:t2.configCard"" Text=""⚙️ ANBIETER-KONFIGURATION"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

              <TextBlock Text=""Streamer.bot Optionen"" Foreground=""#A970FF"" FontWeight=""SemiBold"" FontSize=""12"" Margin=""0,0,0,8""/>
              <Grid Margin=""0,0,0,10""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""190""/></Grid.ColumnDefinitions>
                <TextBlock Text=""User-Variable (heistPointsVariable)"" VerticalAlignment=""Center""/>
                <TextBox x:Name=""TxtPtsVar"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}""/>
              </Grid>
              <Grid Margin=""0,0,0,14""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""120""/></Grid.ColumnDefinitions>
                <TextBlock Text=""Startpunkte neue User"" VerticalAlignment=""Center""/>
                <TextBox x:Name=""TxtDefPts"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" TextAlignment=""Right""/>
              </Grid>

              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>
              <TextBlock Text=""StreamElements Optionen"" Foreground=""#A970FF"" FontWeight=""SemiBold"" FontSize=""12"" Margin=""0,0,0,8""/>
              <Grid Margin=""0,0,0,10""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""210""/></Grid.ColumnDefinitions>
                <TextBlock Text=""Channel ID"" VerticalAlignment=""Center""/>
                <TextBox x:Name=""TxtSeChan"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}""/>
              </Grid>
              <Grid Margin=""0,0,0,12""><Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""170""/><ColumnDefinition Width=""40""/></Grid.ColumnDefinitions>
                <StackPanel><TextBlock Text=""JWT-Token""/><TextBlock Text=""Separat in data\streamelements_jwt.txt"" Style=""{StaticResource HintStyle}""/></StackPanel>
                <PasswordBox x:Name=""PwdSeJwt"" Grid.Column=""1"" Style=""{StaticResource DarkPasswordBox}""/>
                <TextBox x:Name=""TxtSeJwtPlain"" Grid.Column=""1"" Style=""{StaticResource DarkTextBox}"" Visibility=""Collapsed""/>
                <Button x:Name=""BtnToggleJwt"" Grid.Column=""2"" Content=""👁"" Style=""{StaticResource DarkButton}"" Padding=""0"" Margin=""6,0,0,0""/>
              </Grid>

              <Border Background=""#17171E"" BorderBrush=""#3E3E54"" BorderThickness=""1"" CornerRadius=""6"" Padding=""10,8"">
                <TextBlock Text=""🔒 Der JWT-Token wird niemals in settings.json gespeichert, sondern lokal in data\streamelements_jwt.txt."" Style=""{StaticResource HintStyle}""/>
              </Border>
            </StackPanel>

            <Button x:Name=""BtnTestPts"" DockPanel.Dock=""Bottom"" Tag=""i18n:t2.testPts"" Content=""🔌 Punktesystem testen"" Style=""{StaticResource DarkButton}""/>
          </DockPanel>
        </Border>
      </Grid>

      <!-- TAB 3: SPRACHE & TEXTE -->
      <DockPanel x:Name=""TabPanel2"" Visibility=""Collapsed"">
        <Border DockPanel.Dock=""Top"" Style=""{StaticResource CardStyle}"" Padding=""14,10"" Margin=""0,0,0,14"">
          <DockPanel>
            <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
              <TextBlock Tag=""i18n:t3.langLabel"" Text=""Sprache (heistLanguage):"" FontWeight=""SemiBold"" VerticalAlignment=""Center"" Margin=""0,0,12,0""/>
              <ComboBox x:Name=""CmbLang"" Style=""{StaticResource DarkComboBox}"" Width=""200"" Height=""32""/>
            </StackPanel>
            <StackPanel Orientation=""Horizontal"" HorizontalAlignment=""Right"">
              <Button x:Name=""BtnLoadTemplate"" Tag=""i18n:t3.loadTemplate"" Content=""📋 Vorlage übernehmen"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0""/>
              <Button x:Name=""BtnResetTexts"" Tag=""i18n:t3.resetTexts"" Content=""↺ Custom-Texte leeren"" Style=""{StaticResource DarkButton}""/>
            </StackPanel>
          </DockPanel>
        </Border>

        <Grid>
          <Grid.ColumnDefinitions>
            <ColumnDefinition Width=""290""/>
            <ColumnDefinition Width=""14""/>
            <ColumnDefinition Width=""*""/>
          </Grid.ColumnDefinitions>

          <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
            <DockPanel>
              <TextBlock DockPanel.Dock=""Top"" Tag=""i18n:t3.msgListTitle"" Text=""📂 NACHRICHTEN-KEYS (30 TEXTE)"" Style=""{StaticResource CardTitleStyle}""/>
              <ListBox x:Name=""ListMsgs"" Background=""#17171E"" Foreground=""#E8E8F4"" BorderBrush=""#3A3A4C"" BorderThickness=""1"" Padding=""4""/>
            </DockPanel>
          </Border>

          <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
            <DockPanel LastChildFill=""False"">
              <TextBlock x:Name=""LblEditKey"" DockPanel.Dock=""Top"" Text=""✏️ EDITOR"" Style=""{StaticResource CardTitleStyle}""/>
              <TextBox x:Name=""TxtMsgEditor"" DockPanel.Dock=""Top"" Style=""{StaticResource DarkTextBox}"" Height=""110"" TextWrapping=""Wrap"" AcceptsReturn=""True"" VerticalContentAlignment=""Top"" VerticalScrollBarVisibility=""Auto"" Margin=""0,0,0,10""/>
              <TextBlock DockPanel.Dock=""Top"" Tag=""i18n:t3.placeholdersHint"" Text=""Klickbare Platzhalter (fügt an Cursor-Position ein):"" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,6""/>
              <WrapPanel x:Name=""WrapChips"" DockPanel.Dock=""Top"" Margin=""0,0,0,10""/>
              <Border DockPanel.Dock=""Bottom"" Background=""#17171E"" BorderBrush=""#3E3E54"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12,10"">
                <TextBlock x:Name=""TxtMsgPreview"" Foreground=""#C4C4DC"" FontSize=""12.5"" TextWrapping=""Wrap"" LineHeight=""19""/>
              </Border>
            </DockPanel>
          </Border>
        </Grid>
      </DockPanel>

      <!-- TAB 4: UPDATE & KANAL -->
      <Grid x:Name=""TabPanel3"" Visibility=""Collapsed"">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""16""/>
          <ColumnDefinition Width=""*""/>
        </Grid.ColumnDefinitions>

        <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
          <StackPanel>
            <TextBlock Tag=""i18n:t4.channelCard"" Text=""📡 UPDATE-KANAL &amp; AUTOMATIK"" Style=""{StaticResource CardTitleStyle}""/>
            <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

            <Border x:Name=""BdChanStable"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1.5"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,0,0,10"">
              <StackPanel>
                <RadioButton x:Name=""RbChanStable"" Tag=""i18n:t4.stable"" GroupName=""UpdChan"" Content=""📦 Stable (GitHub-Releases)"" Style=""{StaticResource DarkRadio}""/>
                <TextBlock Tag=""i18n:t4.stableDesc"" Text=""Stabile Releases von main."" Style=""{StaticResource HintStyle}"" Margin=""24,4,0,0""/>
              </StackPanel>
            </Border>

            <Border x:Name=""BdChanDev"" Background=""#17171E"" BorderBrush=""#9146FF"" BorderThickness=""1.5"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,0,0,14"">
              <StackPanel>
                <RadioButton x:Name=""RbChanDev"" Tag=""i18n:t4.dev"" GroupName=""UpdChan"" Content=""🧪 Dev / Beta (dev-Branch)"" Style=""{StaticResource DarkRadio}""/>
                <TextBlock Tag=""i18n:t4.devDesc"" Text=""Neueste Builds direkt vom dev-Branch."" Style=""{StaticResource HintStyle}"" Margin=""24,4,0,0""/>
              </StackPanel>
            </Border>

            <CheckBox x:Name=""ChkAutoUpd"" Tag=""i18n:t4.autoUpd"" Content=""Automatisch auf Updates prüfen (alle 24h)"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,10""/>
            <CheckBox x:Name=""ChkNotifyChat"" Tag=""i18n:t4.notifyChat"" Content=""Bei neuem Update im Twitch-Chat benachrichtigen"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,14""/>

            <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>
            <TextBlock Tag=""i18n:t4.tokenCard"" Text=""🔑 GITHUB-TOKEN (OPTIONAL, DPAPI-VERSCHLÜSSELT)"" Style=""{StaticResource CardTitleStyle}""/>
            <TextBlock x:Name=""TxtTokenStatus"" Text=""Status: wird geprüft..."" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,6""/>
            <PasswordBox x:Name=""PwdGitHubToken"" Background=""#17171E"" Foreground=""#F0F0F8"" BorderBrush=""#3A3A4C"" BorderThickness=""1"" Padding=""8,5"" CaretBrush=""#F0F0F8"" Margin=""0,0,0,8""/>
            <Grid>
              <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""8""/><ColumnDefinition Width=""Auto""/></Grid.ColumnDefinitions>
              <Button x:Name=""BtnSaveToken"" Grid.Column=""0"" Tag=""i18n:t4.saveToken"" Content=""🔒 Token verschlüsselt speichern"" Style=""{StaticResource DarkButton}""/>
              <Button x:Name=""BtnClearToken"" Grid.Column=""2"" Tag=""i18n:t4.clearToken"" Content=""🗑️ Entfernen"" Style=""{StaticResource DangerButton}""/>
            </Grid>
          </StackPanel>
        </Border>

        <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
          <DockPanel LastChildFill=""False"">
            <StackPanel DockPanel.Dock=""Top"">
              <TextBlock Tag=""i18n:t4.ctrlCard"" Text=""🚀 UPDATE-STEUERUNG"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

              <Border x:Name=""BdUpdBanner"" Background=""#2E2414"" BorderBrush=""#F59E0B"" BorderThickness=""1.5"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,0,0,12"">
                <StackPanel>
                  <TextBlock Tag=""i18n:t4.installedVer"" Text=""Installierte Version:"" Style=""{StaticResource HintStyle}""/>
                  <TextBlock x:Name=""TxtUpdBannerVer"" Text=""v3.0.0-dev (DEV)"" FontSize=""15"" FontWeight=""Bold"" Foreground=""#FCD34D"" Margin=""0,2,0,4""/>
                  <TextBlock x:Name=""TxtUpdBannerRemote"" Text=""Remote-Version: wird geprüft..."" Foreground=""#FCD34D"" FontSize=""12"" Margin=""0,0,0,2""/>
                  <TextBlock x:Name=""TxtUpdBannerStatus"" Text=""Automatischer Abgleich mit GitHub läuft..."" Foreground=""#FDE68A"" FontSize=""12"" TextWrapping=""Wrap""/>
                </StackPanel>
              </Border>

              <Button x:Name=""BtnCheckNow"" Tag=""i18n:t4.checkUpd"" Content=""🔍 Jetzt auf Updates prüfen"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,8""/>
              <Button x:Name=""BtnDlUpdate"" Tag=""i18n:t4.dlUpd"" Content=""⬇️ Update herunterladen (update.sb)"" Style=""{StaticResource PrimaryButton}"" Margin=""0,0,0,8""/>
              <Button x:Name=""BtnRollback"" Tag=""i18n:t4.rollback"" Content=""⏪ Rollback auf letztes Stable-Release"" Style=""{StaticResource AmberButton}"" Margin=""0,0,0,8""/>
              <Button x:Name=""BtnOpenUpdDir"" Tag=""i18n:t4.openUpdDir"" Content=""📂 Update-Ordner öffnen"" Style=""{StaticResource DarkButton}""/>
            </StackPanel>

            <TextBlock DockPanel.Dock=""Bottom"" Text=""Ablage: plugins\sbot_bankheist\updates\&lt;ver|dev-sha&gt;\update.sb"" Style=""{StaticResource HintStyle}""/>
          </DockPanel>
        </Border>
      </Grid>

      <!-- TAB 5: SYSTEM & STATUS -->
      <Grid x:Name=""TabPanel4"" Visibility=""Collapsed"">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""16""/>
          <ColumnDefinition Width=""*""/>
        </Grid.ColumnDefinitions>

        <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
          <DockPanel LastChildFill=""False"">
            <StackPanel DockPanel.Dock=""Top"">
              <DockPanel Margin=""0,0,0,8"">
                <TextBlock Tag=""i18n:t5.liveCard"" Text=""📡 LIVE-STATUS &amp; NOTFALL-STEUERUNG"" Foreground=""#D7C2FF"" FontWeight=""Bold"" FontSize=""12.5"" VerticalAlignment=""Center""/>
                <StackPanel DockPanel.Dock=""Right"" Orientation=""Horizontal"" HorizontalAlignment=""Right"" VerticalAlignment=""Center"">
                  <Ellipse x:Name=""EllLiveDot"" Width=""8"" Height=""8"" Fill=""#22C55E"" Margin=""0,0,6,0""/>
                  <TextBlock x:Name=""TxtLiveBadge"" Text=""BEREIT"" Foreground=""#4ADE80"" FontSize=""11.5"" FontWeight=""Bold""/>
                </StackPanel>
              </DockPanel>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

              <Border Background=""#17171E"" BorderBrush=""#3E3E54"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,0,0,10"">
                <TextBlock x:Name=""TxtLiveBox"" Foreground=""#E8E8F4"" FontSize=""12.5"" TextWrapping=""Wrap"" LineHeight=""20""/>
              </Border>

              <TextBlock Text=""Join-Timer GUID (heistJoinTimerId)"" Margin=""0,0,0,3""/>
              <TextBox x:Name=""TxtJoinTimer"" Style=""{StaticResource DarkTextBox}"" FontFamily=""Consolas"" FontSize=""11.5"" Margin=""0,0,0,8""/>

              <TextBlock Text=""Cooldown-Timer GUID (heistCooldownTimerId)"" Margin=""0,0,0,3""/>
              <TextBox x:Name=""TxtCdTimer"" Style=""{StaticResource DarkTextBox}"" FontFamily=""Consolas"" FontSize=""11.5"" Margin=""0,0,0,10""/>

              <Button x:Name=""BtnRunSetup"" Tag=""i18n:t5.runSetup"" Content=""⚙️ Setup / Timer-Intervalle synchronisieren"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,8""/>
              <Button x:Name=""BtnResetCd"" Tag=""i18n:t5.resetCd"" Content=""⏱️ Cooldown sofort zurücksetzen"" Style=""{StaticResource AmberButton}"" Margin=""0,0,0,8""/>
              <Button x:Name=""BtnAbortLobby"" Tag=""i18n:t5.abortLobby"" Content=""🛑 Laufende Lobby abbrechen &amp; Einsätze erstatten"" Style=""{StaticResource DangerButton}""/>
            </StackPanel>

            <TextBlock DockPanel.Dock=""Bottom"" Text=""Hinweis: Änderungen werden nach Klick auf „Speichern“ sofort von allen laufenden Actions übernommen."" Style=""{StaticResource HintStyle}""/>
          </DockPanel>
        </Border>

        <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
          <DockPanel LastChildFill=""False"">
            <StackPanel DockPanel.Dock=""Top"">
              <TextBlock Tag=""i18n:t5.diagCard"" Text=""🛠️ DIAGNOSE, DEBUG &amp; ABLAGE"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

              <CheckBox x:Name=""ChkDebug"" Tag=""i18n:t5.debugChk"" Content=""Erweitertes Debug-Logging im Streamer.bot-Log aktivieren"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,14""/>

              <Border Background=""#17171E"" BorderBrush=""#3E3E54"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,0,0,14"">
                <TextBlock Text=""💾 Einheitliche Plugin-Ablagestruktur:&#10;• settings.json: plugins\sbot_bankheist\data\settings.json&#10;• Auto-Backups: plugins\sbot_bankheist\data\backups\ (letzte 10)&#10;• StreamElements JWT: plugins\sbot_bankheist\data\streamelements_jwt.txt&#10;• GitHub Token: plugins\sbot_bankheist\data\github_token.txt&#10;• Updates: plugins\sbot_bankheist\updates\&lt;ver|dev-sha&gt;\"" Style=""{StaticResource HintStyle}"" LineHeight=""18""/>
              </Border>
            </StackPanel>

            <StackPanel DockPanel.Dock=""Bottom"">
              <Grid Margin=""0,0,0,8"">
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                <Button x:Name=""BtnOpenPluginDir"" Grid.Column=""0"" Tag=""i18n:t5.openPluginDir"" Content=""📂 Plugin-Ordner"" Style=""{StaticResource DarkButton}""/>
                <Button x:Name=""BtnOpenDataDir"" Grid.Column=""2"" Tag=""i18n:t5.openDataDir"" Content=""📁 Data-Ordner"" Style=""{StaticResource DarkButton}""/>
              </Grid>
              <Grid>
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                <Button x:Name=""BtnOpenBackupsDir"" Grid.Column=""0"" Tag=""i18n:t5.openBackupsDir"" Content=""🗂️ Backups-Ordner"" Style=""{StaticResource DarkButton}""/>
                <Button x:Name=""BtnMigrate"" Grid.Column=""2"" Tag=""i18n:t5.migrateLegacy"" Content=""📋 Legacy-Migration"" Style=""{StaticResource AmberButton}""/>
              </Grid>
            </StackPanel>
          </DockPanel>
        </Border>
      </Grid>

      <!-- TAB 6: CHANGELOG -->
      <Grid x:Name=""TabPanel5"" Visibility=""Collapsed"">
        <Border Style=""{StaticResource CardStyle}"">
          <DockPanel LastChildFill=""True"">
            <DockPanel DockPanel.Dock=""Top"" Margin=""0,0,0,8"">
              <TextBlock Tag=""i18n:t6.title"" Text=""📜 LETZTE FIXES &amp; ÄNDERUNGEN (GITHUB)"" Foreground=""#D7C2FF"" FontWeight=""Bold"" FontSize=""12.5"" VerticalAlignment=""Center""/>
              <StackPanel DockPanel.Dock=""Right"" Orientation=""Horizontal"" HorizontalAlignment=""Right"">
                <Button x:Name=""BtnLogDev"" Tag=""i18n:t6.devCommits"" Content=""🧪 Dev-Commits"" Style=""{StaticResource DarkButton}"" Padding=""10,5"" Margin=""0,0,6,0""/>
                <Button x:Name=""BtnLogStable"" Tag=""i18n:t6.releases"" Content=""📦 Releases"" Style=""{StaticResource DarkButton}"" Padding=""10,5"" Margin=""0,0,10,0""/>
                <Button x:Name=""BtnLogRefresh"" Tag=""i18n:t6.refresh"" Content=""🔄 Aktualisieren"" Style=""{StaticResource DarkButton}"" Padding=""10,5"" Margin=""0,0,6,0""/>
                <Button x:Name=""BtnLogOpenGitHub"" Tag=""i18n:t6.openGithub"" Content=""🌐 Auf GitHub öffnen"" Style=""{StaticResource DarkButton}"" Padding=""10,5""/>
              </StackPanel>
            </DockPanel>
            <Border DockPanel.Dock=""Top"" Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>
            <TextBlock x:Name=""TxtChangelogMeta"" DockPanel.Dock=""Top"" Text=""Klicke auf „Aktualisieren“ oder wechsle die Ansicht, um die letzten Fixes aus GitHub zu laden."" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,10""/>
            <ScrollViewer VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
              <StackPanel x:Name=""PnlChangelogList"" Margin=""0,0,4,0""/>
            </ScrollViewer>
          </DockPanel>
        </Border>
      </Grid>
    </Grid>
  </DockPanel>
</Window>";
    }

    private Window BuildSettingsWindow()
    {
        Window win = (Window)XamlReader.Parse(BuildSettingsXaml());
        BankheistSettings working = GetLoadedSettings().Clone();
        string workingJwt = GetStreamElementsJwt();

        win.Title = $"Bankheist Settings — v{ScriptVersion} ({working.UpdateChannel.ToUpperInvariant()})";
        ImageSource vaultIcon = CreateVaultWindowIcon();
        if (vaultIcon != null)
            win.Icon = vaultIcon;
        win.SourceInitialized += delegate
        {
            TryEnableDarkTitleBar(new WindowInteropHelper(win).Handle);
        };

        // Helper for brush creation
        Func<byte, byte, byte, SolidColorBrush> brush = delegate (byte r, byte g, byte b)
        {
            return new SolidColorBrush(Color.FromRgb(r, g, b));
        };

        // Find controls
        var txtVerBadge = (TextBlock)win.FindName("TxtVerBadge");
        var bdChanBadge = (Border)win.FindName("BdChanBadge");
        var txtChanBadge = (TextBlock)win.FindName("TxtChanBadge");
        var txtStatus = (TextBlock)win.FindName("TxtStatus");

        var navBtns = new Button[]
        {
            (Button)win.FindName("NavBtn0"),
            (Button)win.FindName("NavBtn1"),
            (Button)win.FindName("NavBtn2"),
            (Button)win.FindName("NavBtn3"),
            (Button)win.FindName("NavBtn4"),
            (Button)win.FindName("NavBtn5")
        };
        var tabPanels = new UIElement[]
        {
            (UIElement)win.FindName("TabPanel0"),
            (UIElement)win.FindName("TabPanel1"),
            (UIElement)win.FindName("TabPanel2"),
            (UIElement)win.FindName("TabPanel3"),
            (UIElement)win.FindName("TabPanel4"),
            (UIElement)win.FindName("TabPanel5")
        };

        Action onChangelogTabSelected = null;

        Action<int> selectTab = delegate (int idx)
        {
            for (int i = 0; i < tabPanels.Length; i++)
            {
                bool active = (i == idx);
                tabPanels[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                navBtns[i].Foreground = active ? brush(255, 255, 255) : brush(154, 154, 176);
                navBtns[i].Background = active ? brush(34, 29, 49) : Brushes.Transparent;
                navBtns[i].BorderBrush = active ? brush(145, 70, 255) : Brushes.Transparent;
                navBtns[i].FontWeight = active ? FontWeights.Bold : FontWeights.Medium;
            }
            if (idx == 5 && onChangelogTabSelected != null)
                onChangelogTabSelected();
        };
        for (int i = 0; i < navBtns.Length; i++)
        {
            int target = i;
            navBtns[i].Click += delegate { selectTab(target); };
        }
        selectTab(0);

        // Tab 1 Sub-Navigation (Allgemein / Erweitert / Sounds & Audio)
        var tab1SubBtns = new Button[]
        {
            (Button)win.FindName("Tab1SubBtn0"),
            (Button)win.FindName("Tab1SubBtn1"),
            (Button)win.FindName("Tab1SubBtn2")
        };
        var tab1SubPanels = new UIElement[]
        {
            (UIElement)win.FindName("Tab1SubPanel0"),
            (UIElement)win.FindName("Tab1SubPanel1"),
            (UIElement)win.FindName("Tab1SubPanel2")
        };
        ConvertContainerToMasonry(tab1SubPanels[0] as FrameworkElement, 340.0, 3, 14.0);
        ConvertContainerToMasonry(tab1SubPanels[1] as FrameworkElement, 340.0, 3, 14.0);

        var cmbVarCat = (ComboBox)win.FindName("CmbVarCat");
        var txtVarSearch = (TextBox)win.FindName("TxtVarSearch");
        var btnVarReload = (Button)win.FindName("BtnVarReload");
        var listPluginVars = (ListBox)win.FindName("ListPluginVars");
        var txtVarSelKey = (TextBlock)win.FindName("TxtVarSelKey");
        var txtVarSelDesc = (TextBlock)win.FindName("TxtVarSelDesc");
        var pnlVarEditInt = (StackPanel)win.FindName("PnlVarEditInt");
        var txtVarIntVal = (TextBox)win.FindName("TxtVarIntVal");
        var btnVarMinus10 = (Button)win.FindName("BtnVarMinus10");
        var btnVarMinus1 = (Button)win.FindName("BtnVarMinus1");
        var btnVarPlus1 = (Button)win.FindName("BtnVarPlus1");
        var btnVarPlus10 = (Button)win.FindName("BtnVarPlus10");
        var btnVarZero = (Button)win.FindName("BtnVarZero");
        var pnlVarEditBool = (StackPanel)win.FindName("PnlVarEditBool");
        var btnVarBoolTrue = (Button)win.FindName("BtnVarBoolTrue");
        var btnVarBoolFalse = (Button)win.FindName("BtnVarBoolFalse");
        var pnlVarEditStr = (StackPanel)win.FindName("PnlVarEditStr");
        var txtVarStrVal = (TextBox)win.FindName("TxtVarStrVal");
        var btnVarApply = (Button)win.FindName("BtnVarApply");
        var btnVarReset = (Button)win.FindName("BtnVarReset");
        var btnVarUnset = (Button)win.FindName("BtnVarUnset");
        var txtCustomVarKey = (TextBox)win.FindName("TxtCustomVarKey");
        var cmbCustomVarType = (ComboBox)win.FindName("CmbCustomVarType");
        var txtCustomVarVal = (TextBox)win.FindName("TxtCustomVarVal");
        var btnCustomVarApply = (Button)win.FindName("BtnCustomVarApply");

        cmbCustomVarType.Items.Add("string");
        cmbCustomVarType.Items.Add("int");
        cmbCustomVarType.Items.Add("long");
        cmbCustomVarType.Items.Add("bool");
        cmbCustomVarType.SelectedIndex = 0;

        PluginVarDescriptor[] allPluginVars = GetKnownPluginVariables();
        List<PluginVarDescriptor> filteredPluginVars = new List<PluginVarDescriptor>();
        bool pluginVarBoolDraft = false;
        bool suppressPluginVarCatChange = false;

        Func<byte, byte, byte, SolidColorBrush> tab1Brush = delegate (byte r, byte g, byte b)
        {
            return new SolidColorBrush(Color.FromRgb(r, g, b));
        };

        Action rebuildPluginVarCategories = delegate
        {
            suppressPluginVarCatChange = true;
            string prevCat = cmbVarCat.SelectedItem != null ? cmbVarCat.SelectedItem.ToString() : "Alle Kategorien";
            cmbVarCat.Items.Clear();
            cmbVarCat.Items.Add("Alle Kategorien");
            var seenCats = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < allPluginVars.Length; i++)
            {
                string c = allPluginVars[i].Category;
                if (!string.IsNullOrEmpty(c) && !seenCats.ContainsKey(c)) { seenCats[c] = true; cmbVarCat.Items.Add(c); }
            }
            int catIdx = 0;
            for (int i = 0; i < cmbVarCat.Items.Count; i++)
            {
                if (string.Equals(cmbVarCat.Items[i].ToString(), prevCat, StringComparison.OrdinalIgnoreCase))
                {
                    catIdx = i;
                    break;
                }
            }
            cmbVarCat.SelectedIndex = catIdx;
            suppressPluginVarCatChange = false;
        };
        rebuildPluginVarCategories();

        Action<bool> updatePluginVarBoolDraftUi = delegate (bool val)
        {
            pluginVarBoolDraft = val;
            btnVarBoolTrue.Opacity = val ? 1.0 : 0.45;
            btnVarBoolFalse.Opacity = val ? 0.45 : 1.0;
        };

        Action loadSelectedPluginVarIntoEditor = delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= filteredPluginVars.Count) return;
            PluginVarDescriptor d = filteredPluginVars[idx];
            string curVal = ReadLivePluginVariable(d.Key, d.Type, d.Persisted);
            string persistTag = d.Persisted ? "" : "  [TEMP]";
            txtVarSelKey.Text = d.Key + "  [" + d.Type.ToUpperInvariant() + "]" + persistTag;
            txtVarSelDesc.Text = d.Description;
            bool isNum = d.Type == "int" || d.Type == "long";
            pnlVarEditInt.Visibility = isNum ? Visibility.Visible : Visibility.Collapsed;
            pnlVarEditBool.Visibility = d.Type == "bool" ? Visibility.Visible : Visibility.Collapsed;
            pnlVarEditStr.Visibility = (!isNum && d.Type != "bool") ? Visibility.Visible : Visibility.Collapsed;
            if (isNum) txtVarIntVal.Text = string.IsNullOrEmpty(curVal) ? "0" : curVal;
            else if (d.Type == "bool") updatePluginVarBoolDraftUi(string.Equals(curVal, "true", StringComparison.OrdinalIgnoreCase));
            else txtVarStrVal.Text = curVal;
        };

        Action<bool> refreshPluginVarsList = delegate (bool reloadDescriptors)
        {
            if (reloadDescriptors)
            {
                allPluginVars = GetKnownPluginVariables();
                rebuildPluginVarCategories();
            }
            string prevKey = (listPluginVars.SelectedIndex >= 0 && listPluginVars.SelectedIndex < filteredPluginVars.Count)
                ? filteredPluginVars[listPluginVars.SelectedIndex].Key : null;
            string cat = cmbVarCat.SelectedItem != null ? cmbVarCat.SelectedItem.ToString() : "Alle Kategorien";
            string q = (txtVarSearch.Text ?? "").Trim().ToLowerInvariant();
            filteredPluginVars.Clear();
            listPluginVars.Items.Clear();
            int selIdx = -1;
            for (int i = 0; i < allPluginVars.Length; i++)
            {
                PluginVarDescriptor d = allPluginVars[i];
                if (cat != "Alle Kategorien" && !string.Equals(d.Category, cat, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrEmpty(q) &&
                    d.Key.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0 &&
                    d.Description.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0) continue;
                filteredPluginVars.Add(d);
                string liveVal = ReadLivePluginVariable(d.Key, d.Type, d.Persisted);
                string shortVal = liveVal.Length > 28 ? (liveVal.Substring(0, 25) + "...") : liveVal;
                string tag = d.Type == "int" ? "[INT] " : (d.Type == "long" ? "[LONG]" : (d.Type == "bool" ? "[BOOL]" : "[STR] "));
                string tempTag = d.Persisted ? "" : "[TEMP] ";
                listPluginVars.Items.Add(tag + " " + tempTag + d.Key + "  =  " + (string.IsNullOrEmpty(shortVal) ? "\"\"" : shortVal));
                if (prevKey != null && string.Equals(prevKey, d.Key, StringComparison.OrdinalIgnoreCase))
                    selIdx = filteredPluginVars.Count - 1;
            }
            if (selIdx >= 0) listPluginVars.SelectedIndex = selIdx;
            else if (listPluginVars.Items.Count > 0) listPluginVars.SelectedIndex = 0;
            loadSelectedPluginVarIntoEditor();
        };

        Action<int> selectTab1Sub = delegate (int idx)
        {
            for (int i = 0; i < tab1SubPanels.Length; i++)
            {
                bool active = (i == idx);
                tab1SubPanels[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                tab1SubBtns[i].Background = active ? tab1Brush(46, 34, 72) : tab1Brush(42, 42, 56);
                tab1SubBtns[i].BorderBrush = active ? tab1Brush(145, 70, 255) : tab1Brush(66, 66, 86);
                tab1SubBtns[i].Foreground = active ? tab1Brush(215, 194, 255) : tab1Brush(220, 220, 235);
            }
            if (idx == 1) refreshPluginVarsList(true);
        };
        tab1SubBtns[0].Click += delegate { selectTab1Sub(0); };
        tab1SubBtns[1].Click += delegate { selectTab1Sub(1); };
        tab1SubBtns[2].Click += delegate { selectTab1Sub(2); };
        selectTab1Sub(0);

        cmbVarCat.SelectionChanged += delegate { if (!suppressPluginVarCatChange) refreshPluginVarsList(false); };
        txtVarSearch.TextChanged += delegate { refreshPluginVarsList(false); };
        btnVarReload.Click += delegate { refreshPluginVarsList(true); txtStatus.Text = "🔄 Alle Live-Variablen frisch aus Streamer.bot geladen."; };
        listPluginVars.SelectionChanged += delegate { loadSelectedPluginVarIntoEditor(); };

        Action<long> stepPluginVarNum = delegate (long delta)
        {
            long cur;
            long.TryParse((txtVarIntVal.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out cur);
            txtVarIntVal.Text = (cur + delta).ToString(CultureInfo.InvariantCulture);
        };
        btnVarMinus10.Click += delegate { stepPluginVarNum(-10); };
        btnVarMinus1.Click += delegate { stepPluginVarNum(-1); };
        btnVarPlus1.Click += delegate { stepPluginVarNum(1); };
        btnVarPlus10.Click += delegate { stepPluginVarNum(10); };
        btnVarZero.Click += delegate { txtVarIntVal.Text = "0"; };
        btnVarBoolTrue.Click += delegate { updatePluginVarBoolDraftUi(true); };
        btnVarBoolFalse.Click += delegate { updatePluginVarBoolDraftUi(false); };

        btnVarApply.Click += delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= filteredPluginVars.Count) return;
            PluginVarDescriptor d = filteredPluginVars[idx];
            bool isNum = d.Type == "int" || d.Type == "long";
            string raw = isNum ? txtVarIntVal.Text : (d.Type == "bool" ? (pluginVarBoolDraft ? "true" : "false") : txtVarStrVal.Text);
            string err;
            if (WriteLivePluginVariable(d.Key, d.Type, raw, d.Persisted, out err))
            {
                refreshPluginVarsList(false);
                txtStatus.Text = "✅ Live gesetzt: " + d.Key + " = " + raw;
            }
            else
            {
                txtStatus.Text = "⚠️ Fehler: " + err;
            }
        };
        btnVarReset.Click += delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= filteredPluginVars.Count) return;
            PluginVarDescriptor d = filteredPluginVars[idx];
            string err;
            if (WriteLivePluginVariable(d.Key, d.Type, d.DefaultValue, d.Persisted, out err))
            {
                refreshPluginVarsList(false);
                txtStatus.Text = "↺ Auf Standard zurückgesetzt: " + d.Key + " = " + d.DefaultValue;
            }
        };
        btnVarUnset.Click += delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= filteredPluginVars.Count) return;
            PluginVarDescriptor d = filteredPluginVars[idx];
            try
            {
                CPH.UnsetGlobalVar(d.Key, d.Persisted);
                refreshPluginVarsList(false);
                txtStatus.Text = "🗑️ Variable gelöscht (Unset): " + d.Key;
            }
            catch (Exception ex) { txtStatus.Text = "⚠️ Unset fehlgeschlagen: " + SanitizeLogText(ex.Message); }
        };
        btnCustomVarApply.Click += delegate
        {
            string k = (txtCustomVarKey.Text ?? "").Trim();
            string t = cmbCustomVarType.SelectedItem != null ? cmbCustomVarType.SelectedItem.ToString() : "string";
            string v = txtCustomVarVal.Text ?? "";
            string err;
            if (WriteLivePluginVariable(k, t, v, true, out err))
            {
                refreshPluginVarsList(true);
                txtStatus.Text = "✅ Freie Variable live gesetzt: " + k + " (" + t + ") = " + v;
            }
            else
            {
                txtStatus.Text = "⚠️ " + err;
            }
        };

        Action<string> applyChanBadge = delegate (string ch)
        {
            bool isDev = string.Equals(ch, "dev", StringComparison.OrdinalIgnoreCase);
            txtVerBadge.Text = "v" + ScriptVersion;
            txtChanBadge.Text = "CHANNEL: " + (isDev ? "DEV" : "STABLE");
            txtChanBadge.Foreground = isDev ? brush(251, 191, 36) : brush(74, 222, 128);
            bdChanBadge.Background = isDev ? brush(58, 43, 18) : brush(20, 50, 34);
            bdChanBadge.BorderBrush = isDev ? brush(180, 116, 9) : brush(34, 197, 94);
        };
        applyChanBadge(working.UpdateChannel);
        txtStatus.Text = "Bereit  •  " + FormatChatSafePath(GetSettingsFilePath(), false);

        // Tab 1 controls
        var txtMinBet = (TextBox)win.FindName("TxtMinBet");
        var txtMaxBet = (TextBox)win.FindName("TxtMaxBet");
        var txtMinPart = (TextBox)win.FindName("TxtMinPart");
        var txtMult = (TextBox)win.FindName("TxtMult");
        var txtJoinTime = (TextBox)win.FindName("TxtJoinTime");
        var txtHeistDuration = (TextBox)win.FindName("TxtHeistDuration");
        var txtGetawayDuration = (TextBox)win.FindName("TxtGetawayDuration");
        var txtCooldown = (TextBox)win.FindName("TxtCooldown");
        var sldBc = (Slider)win.FindName("SldChanceBc");
        var sldMod = (Slider)win.FindName("SldChanceMod");
        var sldVip = (Slider)win.FindName("SldChanceVip");
        var sldUser = (Slider)win.FindName("SldChanceUser");
        var lblBc = (TextBlock)win.FindName("LblChanceBc");
        var lblMod = (TextBlock)win.FindName("LblChanceMod");
        var lblVip = (TextBlock)win.FindName("LblChanceVip");
        var lblUser = (TextBlock)win.FindName("LblChanceUser");
        var sldBonusPerStep = (Slider)win.FindName("SldBonusPerStep");
        var txtBonusPerStep = (TextBox)win.FindName("TxtBonusPerStep");
        var lblBonusPerStep = (TextBlock)win.FindName("LblBonusPerStep");
        var txtBonusStepPlayers = (TextBox)win.FindName("TxtBonusStepPlayers");
        var txtCalcPreview = (TextBlock)win.FindName("TxtCalcPreview");

        // Tab 1 Sub-Menu 2 (Sounds & Audio) controls
        var chkSoundsEnabled = (CheckBox)win.FindName("ChkSoundsEnabled");
        var sldSfxVol = (Slider)win.FindName("SldSfxVol");
        var lblSfxVol = (TextBlock)win.FindName("LblSfxVol");
        var sldBgmVol = (Slider)win.FindName("SldBgmVol");
        var lblBgmVol = (TextBlock)win.FindName("LblBgmVol");
        var btnStopAllSounds = (Button)win.FindName("BtnStopAllSounds");

        var txtSndStart = (TextBox)win.FindName("TxtSndStart");
        var txtSndAbort = (TextBox)win.FindName("TxtSndAbort");
        var txtSndSuccess = (TextBox)win.FindName("TxtSndSuccess");
        var txtSndPartial = (TextBox)win.FindName("TxtSndPartial");
        var txtSndFailed = (TextBox)win.FindName("TxtSndFailed");
        var txtSndBgmWaiting = (TextBox)win.FindName("TxtSndBgmWaiting");
        var txtSndBgmHeist = (TextBox)win.FindName("TxtSndBgmHeist");
        var txtSndBgmGetaway = (TextBox)win.FindName("TxtSndBgmGetaway");

        // Tab 2 controls
        var rbPtsSb = (RadioButton)win.FindName("RbPtsSb");
        var rbPtsSe = (RadioButton)win.FindName("RbPtsSe");
        var txtWordPoints = (TextBox)win.FindName("TxtWordPoints");
        var txtApiTimeout = (TextBox)win.FindName("TxtApiTimeout");
        var txtPtsVar = (TextBox)win.FindName("TxtPtsVar");
        var txtDefPts = (TextBox)win.FindName("TxtDefPts");
        var txtSeChan = (TextBox)win.FindName("TxtSeChan");
        var pwdSeJwt = (PasswordBox)win.FindName("PwdSeJwt");
        var txtSeJwtPlain = (TextBox)win.FindName("TxtSeJwtPlain");
        var btnToggleJwt = (Button)win.FindName("BtnToggleJwt");
        var btnTestPts = (Button)win.FindName("BtnTestPts");

        // Tab 3 controls
        var cmbLang = (ComboBox)win.FindName("CmbLang");
        var btnLoadTemplate = (Button)win.FindName("BtnLoadTemplate");
        var btnResetTexts = (Button)win.FindName("BtnResetTexts");
        var listMsgs = (ListBox)win.FindName("ListMsgs");
        var lblEditKey = (TextBlock)win.FindName("LblEditKey");
        var txtMsgEditor = (TextBox)win.FindName("TxtMsgEditor");
        var wrapChips = (WrapPanel)win.FindName("WrapChips");
        var txtMsgPreview = (TextBlock)win.FindName("TxtMsgPreview");

        // Tab 4 controls
        var bdUpdBanner = (Border)win.FindName("BdUpdBanner");
        var txtUpdBannerVer = (TextBlock)win.FindName("TxtUpdBannerVer");
        var txtUpdBannerRemote = (TextBlock)win.FindName("TxtUpdBannerRemote");
        var txtUpdBannerStatus = (TextBlock)win.FindName("TxtUpdBannerStatus");
        bool isWindowClosed = false;
        win.Closed += delegate { isWindowClosed = true; StopPreviewAudio(); };
        bool suppressChanCheck = false;
        var rbChanStable = (RadioButton)win.FindName("RbChanStable");
        var rbChanDev = (RadioButton)win.FindName("RbChanDev");
        var chkAutoUpd = (CheckBox)win.FindName("ChkAutoUpd");
        var chkNotifyChat = (CheckBox)win.FindName("ChkNotifyChat");
        var txtTokenStatus = (TextBlock)win.FindName("TxtTokenStatus");
        var pwdGitHubToken = (PasswordBox)win.FindName("PwdGitHubToken");
        var btnSaveToken = (Button)win.FindName("BtnSaveToken");
        var btnClearToken = (Button)win.FindName("BtnClearToken");
        var btnCheckNow = (Button)win.FindName("BtnCheckNow");
        var btnDlUpdate = (Button)win.FindName("BtnDlUpdate");
        var btnRollback = (Button)win.FindName("BtnRollback");
        var btnOpenUpdDir = (Button)win.FindName("BtnOpenUpdDir");

        // Tab 5 controls
        var txtJoinTimer = (TextBox)win.FindName("TxtJoinTimer");
        var txtCdTimer = (TextBox)win.FindName("TxtCdTimer");
        var chkDebug = (CheckBox)win.FindName("ChkDebug");
        var btnOpenPluginDir = (Button)win.FindName("BtnOpenPluginDir");
        var btnMigrate = (Button)win.FindName("BtnMigrate");
        var txtLiveBox = (TextBlock)win.FindName("TxtLiveBox");
        var btnRunSetup = (Button)win.FindName("BtnRunSetup");
        var btnResetCd = (Button)win.FindName("BtnResetCd");
        var btnAbortLobby = (Button)win.FindName("BtnAbortLobby");

        // Footer buttons
        var btnDefaults = (Button)win.FindName("BtnDefaults");
        var btnCancel = (Button)win.FindName("BtnCancel");
        var btnSave = (Button)win.FindName("BtnSave");

        string[] langCodes = new string[] { "de", "en", "es", "fr", "pt-br", "tr", "nl", "pl", "custom" };
        foreach (string lc in langCodes) cmbLang.Items.Add(lc);
        foreach (string k in MessageKeys) listMsgs.Items.Add(k);

        string currentGuiLang = ResolveGuiLanguage(working.Language);
        Action<string> applyGuiLanguage = delegate (string selectedLang)
        {
            currentGuiLang = ResolveGuiLanguage(selectedLang);
            win.Title = $"{UiText("win.title", currentGuiLang)} — v{ScriptVersion} ({working.UpdateChannel.ToUpperInvariant()})";
            ApplyGuiLanguageToTree(win, currentGuiLang);
        };

        bool jwtVisible = false;
        Func<string> getCurrentJwt = delegate { return jwtVisible ? (txtSeJwtPlain.Text ?? "") : (pwdSeJwt.Password ?? ""); };

        Action updateCalcPreview = delegate
        {
            long maxB = TryConvertToLong(txtMaxBet.Text, out long parsedMax) ? Math.Max(1, parsedMax) : 2000;
            double mult = TryConvertToDouble(txtMult.Text, out double parsedMult) && parsedMult > 0 ? parsedMult : 1.8;
            long exWin = CalculatePayout(500, mult);
            long maxWin = CalculatePayout(maxB, mult);
            double bonusStep = TryConvertToDouble(txtBonusPerStep.Text, out double parsedBonus) ? ClampSurvivalBonus(parsedBonus) : ClampSurvivalBonus(sldBonusPerStep.Value);
            int stepPlayers = TryConvertToInt(txtBonusStepPlayers.Text, out int parsedStep) && parsedStep >= 1 ? parsedStep : 1;
            int userBase = (int)sldUser.Value;
            double bonusAt10 = CalculateCrewSurvivalBonus(10, bonusStep, stepPlayers);
            double effAt10 = CalculateEffectiveSurvivalChance(userBase, 10, bonusStep, stepPlayers);
            txtCalcPreview.Text = $"📊 Live-Rechenbeispiel:\n" +
                                  $"500 Einsatz × {mult.ToString("0.00", CultureInfo.InvariantCulture)} = {exWin} Auszahlung (+{exWin - 500} Gewinn) | Max ({maxB}) → {maxWin}\n" +
                                  $"👥 Crew-Bonus (10 Spieler, +{bonusStep.ToString("0.00", CultureInfo.InvariantCulture)}% je {stepPlayers} weitere): +{bonusAt10.ToString("0.00", CultureInfo.InvariantCulture)}% → Zuschauer: {effAt10.ToString("0.00", CultureInfo.InvariantCulture)}%";
        };

        var bdPtsSb = (Border)win.FindName("BdPtsSb");
        var bdPtsSe = (Border)win.FindName("BdPtsSe");
        var bdChanStable = (Border)win.FindName("BdChanStable");
        var bdChanDev = (Border)win.FindName("BdChanDev");

        Action<Border, bool> styleRadioCard = delegate (Border bd, bool selected)
        {
            if (bd == null) return;
            bd.BorderBrush = selected ? brush(145, 70, 255) : brush(56, 56, 74);
            bd.Background = selected ? brush(36, 30, 52) : brush(27, 27, 35);
        };

        Action updateProviderState = delegate
        {
            bool isSe = rbPtsSe.IsChecked == true;
            txtPtsVar.IsEnabled = !isSe;
            txtDefPts.IsEnabled = !isSe;
            txtSeChan.IsEnabled = isSe;
            pwdSeJwt.IsEnabled = isSe;
            txtSeJwtPlain.IsEnabled = isSe;
            btnToggleJwt.IsEnabled = isSe;
            styleRadioCard(bdPtsSb, !isSe);
            styleRadioCard(bdPtsSe, isSe);
        };

        Action updateChannelCards = delegate
        {
            bool isDev = rbChanDev.IsChecked == true;
            styleRadioCard(bdChanStable, !isDev);
            styleRadioCard(bdChanDev, isDev);
        };

        var ellLiveDot = (System.Windows.Shapes.Ellipse)win.FindName("EllLiveDot");
        var txtLiveBadge = (TextBlock)win.FindName("TxtLiveBadge");

        Action refreshLiveStatus = delegate
        {
            GetLiveStatusInfo(out string badgeText, out string stateCode, out string detailsText);
            txtLiveBox.Text = detailsText;
            if (txtLiveBadge != null) txtLiveBadge.Text = badgeText;
            if (ellLiveDot != null && txtLiveBadge != null)
            {
                if (stateCode == "executing")
                {
                    ellLiveDot.Fill = brush(56, 189, 248);
                    txtLiveBadge.Foreground = brush(125, 211, 252);
                }
                else if (stateCode == "active")
                {
                    ellLiveDot.Fill = brush(145, 70, 255);
                    txtLiveBadge.Foreground = brush(196, 155, 255);
                }
                else if (stateCode == "cooldown")
                {
                    ellLiveDot.Fill = brush(245, 158, 11);
                    txtLiveBadge.Foreground = brush(251, 191, 36);
                }
                else
                {
                    ellLiveDot.Fill = brush(34, 197, 94);
                    txtLiveBadge.Foreground = brush(74, 222, 128);
                }
            }
        };

        bool suppressBonusSync = false;

        Action<BankheistSettings> bindToUi = delegate (BankheistSettings s)
        {
            txtMinBet.Text = s.MinBet.ToString(CultureInfo.InvariantCulture);
            txtMaxBet.Text = s.MaxBet.ToString(CultureInfo.InvariantCulture);
            txtMinPart.Text = s.MinParticipants.ToString(CultureInfo.InvariantCulture);
            txtMult.Text = s.WinMultiplier.ToString("0.00", CultureInfo.InvariantCulture);
            txtJoinTime.Text = s.JoinTime.ToString(CultureInfo.InvariantCulture);
            txtHeistDuration.Text = Math.Max(0, s.HeistDuration).ToString(CultureInfo.InvariantCulture);
            txtGetawayDuration.Text = Math.Max(0, s.GetawayDuration).ToString(CultureInfo.InvariantCulture);
            txtCooldown.Text = s.Cooldown.ToString(CultureInfo.InvariantCulture);

            sldBc.Value = ClampPercentage(s.ChanceBroadcaster);
            sldMod.Value = ClampPercentage(s.ChanceMod);
            sldVip.Value = ClampPercentage(s.ChanceVip);
            sldUser.Value = ClampPercentage(s.ChanceUser);
            lblBc.Text = ((int)sldBc.Value) + " %";
            lblMod.Text = ((int)sldMod.Value) + " %";
            lblVip.Text = ((int)sldVip.Value) + " %";
            lblUser.Text = ((int)sldUser.Value) + " %";

            suppressBonusSync = true;
            double cleanBonus = ClampSurvivalBonus(s.SurvivalBonusPerStep);
            sldBonusPerStep.Value = cleanBonus;
            txtBonusPerStep.Text = cleanBonus.ToString("0.00", CultureInfo.InvariantCulture);
            lblBonusPerStep.Text = "+" + cleanBonus.ToString("0.00", CultureInfo.InvariantCulture) + " %";
            txtBonusStepPlayers.Text = Math.Max(1, s.SurvivalBonusStepPlayers).ToString(CultureInfo.InvariantCulture);
            suppressBonusSync = false;
            updateCalcPreview();

            chkSoundsEnabled.IsChecked = s.SoundsEnabled;
            sldSfxVol.Value = ClampPercentage(s.SoundSfxVolume);
            lblSfxVol.Text = ((int)sldSfxVol.Value) + " %";
            sldBgmVol.Value = ClampPercentage(s.SoundBgmVolume);
            lblBgmVol.Text = ((int)sldBgmVol.Value) + " %";
            txtSndStart.Text = s.SoundStart ?? "";
            txtSndAbort.Text = s.SoundAbort ?? "";
            txtSndSuccess.Text = s.SoundSuccess ?? "";
            txtSndPartial.Text = s.SoundPartial ?? "";
            txtSndFailed.Text = s.SoundFailed ?? "";
            txtSndBgmWaiting.Text = s.SoundBgmWaiting ?? "";
            txtSndBgmHeist.Text = s.SoundBgmHeist ?? "";
            txtSndBgmGetaway.Text = s.SoundBgmGetaway ?? "";

            rbPtsSe.IsChecked = s.PointsSystem == "streamelements";
            rbPtsSb.IsChecked = s.PointsSystem != "streamelements";
            txtWordPoints.Text = s.WordPoints ?? "";
            txtApiTimeout.Text = s.PointsApiTimeoutMs.ToString(CultureInfo.InvariantCulture);
            txtPtsVar.Text = s.PointsVariable ?? "points";
            txtDefPts.Text = s.DefaultPoints.ToString(CultureInfo.InvariantCulture);
            txtSeChan.Text = s.StreamElementsChannelId ?? "";
            updateProviderState();

            string effectiveLang = string.IsNullOrWhiteSpace(s.Language) ? GetStoredLanguageFast() : NormalizeLanguage(s.Language);
            cmbLang.SelectedItem = effectiveLang;
            applyGuiLanguage(effectiveLang);
            suppressChanCheck = true;
            rbChanDev.IsChecked = s.UpdateChannel == "dev";
            rbChanStable.IsChecked = s.UpdateChannel != "dev";
            updateChannelCards();
            suppressChanCheck = false;
            chkAutoUpd.IsChecked = s.CheckForUpdates;
            chkNotifyChat.IsChecked = s.UpdateNotifyChat;
            txtUpdBannerVer.Text = $"v{ScriptVersion} ({s.UpdateChannel.ToUpperInvariant()})";

            txtJoinTimer.Text = s.JoinTimerId ?? "";
            txtCdTimer.Text = s.CooldownTimerId ?? "";
            chkDebug.IsChecked = s.DebugApiErrors;
            refreshLiveStatus();
        };

        pwdSeJwt.Password = workingJwt;
        txtSeJwtPlain.Text = workingJwt;
        bindToUi(working);

        // Slider & preview events
        sldBc.ValueChanged += delegate { lblBc.Text = ((int)sldBc.Value) + " %"; };
        sldMod.ValueChanged += delegate { lblMod.Text = ((int)sldMod.Value) + " %"; };
        sldVip.ValueChanged += delegate { lblVip.Text = ((int)sldVip.Value) + " %"; };
        sldUser.ValueChanged += delegate { lblUser.Text = ((int)sldUser.Value) + " %"; updateCalcPreview(); };
        txtMaxBet.TextChanged += delegate { updateCalcPreview(); };
        txtMult.TextChanged += delegate { updateCalcPreview(); };

        sldBonusPerStep.ValueChanged += delegate
        {
            if (suppressBonusSync) return;
            suppressBonusSync = true;
            double v = ClampSurvivalBonus(sldBonusPerStep.Value);
            txtBonusPerStep.Text = v.ToString("0.00", CultureInfo.InvariantCulture);
            lblBonusPerStep.Text = "+" + v.ToString("0.00", CultureInfo.InvariantCulture) + " %";
            suppressBonusSync = false;
            updateCalcPreview();
        };
        txtBonusPerStep.TextChanged += delegate
        {
            if (suppressBonusSync) return;
            if (TryConvertToDouble(txtBonusPerStep.Text, out double parsed))
            {
                suppressBonusSync = true;
                double v = ClampSurvivalBonus(parsed);
                sldBonusPerStep.Value = v;
                lblBonusPerStep.Text = "+" + v.ToString("0.00", CultureInfo.InvariantCulture) + " %";
                suppressBonusSync = false;
                updateCalcPreview();
            }
        };
        txtBonusStepPlayers.TextChanged += delegate { updateCalcPreview(); };

        // Sounds & Audio events
        sldSfxVol.ValueChanged += delegate { lblSfxVol.Text = ((int)sldSfxVol.Value) + " %"; };
        sldBgmVol.ValueChanged += delegate { lblBgmVol.Text = ((int)sldBgmVol.Value) + " %"; };
        btnStopAllSounds.Click += delegate
        {
            StopAllAudio();
            txtStatus.Text = "⏹ Alle Sounds & Hintergrundmusik gestoppt.";
        };

        Action<TextBox, string, string, string, bool, string> wireSoundSlot = delegate (TextBox targetBox, string browseBtnName, string testBtnName, string clearBtnName, bool isBgm, string canonicalFileName)
        {
            var btnBrowse = (Button)win.FindName(browseBtnName);
            var btnTest = (Button)win.FindName(testBtnName);
            var btnClear = (Button)win.FindName(clearBtnName);

            if (btnBrowse != null)
            {
                btnBrowse.Click += delegate
                {
                    try
                    {
                        string audioDir = GetAudioAssetsDirectory();
                        Directory.CreateDirectory(audioDir);

                        var dlg = new Microsoft.Win32.OpenFileDialog
                        {
                            Title = "Audiodatei auswählen (wird in data\\assets\\audio\\ gespeichert)",
                            Filter = "Audio-Dateien (*.mp3;*.wav;*.wma;*.m4a;*.aac)|*.mp3;*.wav;*.wma;*.m4a;*.aac|Alle Dateien (*.*)|*.*",
                            CheckFileExists = true,
                            InitialDirectory = audioDir
                        };
                        string existing = ResolveAudioFilePath(targetBox.Text);
                        if (!string.IsNullOrEmpty(existing))
                        {
                            string dirPath = Path.GetDirectoryName(existing);
                            if (!string.IsNullOrEmpty(dirPath) && Directory.Exists(dirPath))
                                dlg.InitialDirectory = dirPath;
                        }
                        if (dlg.ShowDialog(win) == true)
                        {
                            string srcFull = Path.GetFullPath(dlg.FileName);
                            string audioDirFull = Path.GetFullPath(audioDir).TrimEnd('\\') + "\\";
                            if (srcFull.StartsWith(audioDirFull, StringComparison.OrdinalIgnoreCase))
                            {
                                string rel = RelativeAudioPrefix + Path.GetFileName(srcFull);
                                targetBox.Text = rel;
                                txtStatus.Text = "🎵 Audiodatei gewählt: " + rel;
                            }
                            else
                            {
                                string ext = Path.GetExtension(srcFull);
                                string targetName = !string.IsNullOrWhiteSpace(canonicalFileName)
                                    ? (Path.GetFileNameWithoutExtension(canonicalFileName) + (string.IsNullOrEmpty(ext) ? ".mp3" : ext.ToLowerInvariant()))
                                    : Path.GetFileName(srcFull);
                                string destFull = Path.Combine(audioDir, targetName);
                                File.Copy(srcFull, destFull, true);
                                string rel = RelativeAudioPrefix + targetName;
                                targetBox.Text = rel;
                                txtStatus.Text = "🎵 Kopiert & gespeichert: " + rel;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        txtStatus.Text = "⚠️ Dateiauswahl fehlgeschlagen: " + SanitizeLogText(ex.Message);
                    }
                };
            }

            if (btnTest != null)
            {
                btnTest.Click += delegate
                {
                    string raw = (targetBox.Text ?? "").Trim().Trim('"');
                    if (string.IsNullOrEmpty(raw))
                    {
                        txtStatus.Text = "ℹ️ Kein Sound-Pfad hinterlegt.";
                        return;
                    }
                    string resolved = ResolveAudioFilePath(raw);
                    if (!File.Exists(resolved))
                    {
                        txtStatus.Text = "⚠️ Datei nicht gefunden in data\\assets\\audio\\: " + Path.GetFileName(resolved);
                        return;
                    }
                    int vol = isBgm ? (int)sldBgmVol.Value : (int)sldSfxVol.Value;
                    PreviewAudioFile(resolved, vol, isBgm);
                    txtStatus.Text = (isBgm ? "🔁 BGM-Vorschau läuft: " : "▶ SFX-Vorschau: ") + Path.GetFileName(resolved);
                };
            }

            if (btnClear != null)
            {
                btnClear.Click += delegate
                {
                    targetBox.Text = "";
                    txtStatus.Text = "✕ Sound-Pfad geleert.";
                };
            }
        };

        wireSoundSlot(txtSndStart, "BtnBrowseSndStart", "BtnTestSndStart", "BtnClearSndStart", false, DefaultSoundStartFile);
        wireSoundSlot(txtSndAbort, "BtnBrowseSndAbort", "BtnTestSndAbort", "BtnClearSndAbort", false, DefaultSoundAbortFile);
        wireSoundSlot(txtSndSuccess, "BtnBrowseSndSuccess", "BtnTestSndSuccess", "BtnClearSndSuccess", false, DefaultSoundSuccessFile);
        wireSoundSlot(txtSndPartial, "BtnBrowseSndPartial", "BtnTestSndPartial", "BtnClearSndPartial", false, DefaultSoundPartialFile);
        wireSoundSlot(txtSndFailed, "BtnBrowseSndFailed", "BtnTestSndFailed", "BtnClearSndFailed", false, DefaultSoundFailedFile);
        wireSoundSlot(txtSndBgmWaiting, "BtnBrowseSndBgmWaiting", "BtnTestSndBgmWaiting", "BtnClearSndBgmWaiting", true, DefaultSoundBgmWaitingFile);
        wireSoundSlot(txtSndBgmHeist, "BtnBrowseSndBgmHeist", "BtnTestSndBgmHeist", "BtnClearSndBgmHeist", true, DefaultSoundBgmHeistFile);
        wireSoundSlot(txtSndBgmGetaway, "BtnBrowseSndBgmGetaway", "BtnTestSndBgmGetaway", "BtnClearSndBgmGetaway", true, DefaultSoundBgmGetawayFile);

        // Tab 2 radio card events
        rbPtsSb.Checked += delegate { updateProviderState(); };
        rbPtsSe.Checked += delegate { updateProviderState(); };
        btnToggleJwt.Click += delegate
        {
            if (!jwtVisible)
            {
                txtSeJwtPlain.Text = pwdSeJwt.Password;
                pwdSeJwt.Visibility = Visibility.Collapsed;
                txtSeJwtPlain.Visibility = Visibility.Visible;
                jwtVisible = true;
            }
            else
            {
                pwdSeJwt.Password = txtSeJwtPlain.Text;
                txtSeJwtPlain.Visibility = Visibility.Collapsed;
                pwdSeJwt.Visibility = Visibility.Visible;
                jwtVisible = false;
            }
        };
        btnTestPts.Click += delegate
        {
            if (rbPtsSe.IsChecked == true)
            {
                if (string.IsNullOrWhiteSpace(txtSeChan.Text) || string.IsNullOrWhiteSpace(getCurrentJwt()))
                {
                    MessageBox.Show(win, "Bitte zuerst StreamElements Channel ID und JWT-Token eingeben.", "Verbindungstest", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                MessageBox.Show(win, "StreamElements Channel ID und JWT sind hinterlegt. Nach dem Speichern per !raub status im Chat prüfen.", "Verbindungstest", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(win, $"Streamer.bot Punktesystem aktiv.\nVariable: '{txtPtsVar.Text.Trim()}'\nStartpunkte: {txtDefPts.Text.Trim()}", "Verbindungstest", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        };

        // Tab 3 events & placeholder chips
        string[] placeholders = new string[] { "%user%", "%command%", "%amount%", "%min%", "%max%", "%remainingTime%", "%cooldown%", "%survivors%", "%caught%", "%payout%", "%currentPoints%", "%totalBet%", "%players%", "%latestVersion%", "%filePath%" };
        foreach (string ph in placeholders)
        {
            string token = ph;
            var chip = new Button
            {
                Content = token,
                Background = brush(46, 34, 72),
                Foreground = brush(212, 181, 255),
                BorderBrush = brush(107, 63, 160),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 5, 5),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11
            };
            chip.Click += delegate
            {
                int pos = txtMsgEditor.CaretIndex;
                txtMsgEditor.Text = (txtMsgEditor.Text ?? "").Insert(pos, token);
                txtMsgEditor.CaretIndex = pos + token.Length;
                txtMsgEditor.Focus();
            };
            wrapChips.Children.Add(chip);
        }

        bool suppressMsgEdit = false;
        Action refreshMsgPreview = delegate
        {
            string txt = txtMsgEditor.Text ?? "";
            string preview = txt
                .Replace("%user%", "NeoShadow02")
                .Replace("%command%", "!raub")
                .Replace("%amount%", "500")
                .Replace("%min%", txtMinBet.Text)
                .Replace("%max%", txtMaxBet.Text)
                .Replace("%remainingTime%", txtJoinTime.Text)
                .Replace("%cooldown%", txtCooldown.Text)
                .Replace("%survivors%", "NeoShadow02, ModMax")
                .Replace("%caught%", "Viewer123")
                .Replace("%payout%", "1800")
                .Replace("%currentPoints%", "1250")
                .Replace("%totalBet%", "1500")
                .Replace("%players%", "3")
                .Replace("%latestVersion%", "3.0.0")
                .Replace("%currentVersion%", ScriptVersion)
                .Replace("%pointsWord%", string.IsNullOrWhiteSpace(txtWordPoints.Text) ? "Punkte" : txtWordPoints.Text.Trim())
                .Replace("%filePath%", ".\\Streamerbot\\plugins\\sbot_bankheist\\updates\\3.0.0\\update.sb");
            txtMsgPreview.Text = "💬 Live-Chat-Vorschau:\nBot: " + preview;
        };

        listMsgs.SelectionChanged += delegate
        {
            if (listMsgs.SelectedItem == null) return;
            string key = listMsgs.SelectedItem.ToString();
            lblEditKey.Text = "✏️ EDITOR: " + key;
            suppressMsgEdit = true;
            string selectedLang = cmbLang.SelectedItem != null ? cmbLang.SelectedItem.ToString() : ResolveGuiLanguage(working.Language);
            if (working.CustomMessages.TryGetValue(key, out string customVal) && !string.IsNullOrEmpty(customVal))
                txtMsgEditor.Text = customVal;
            else
                txtMsgEditor.Text = GetBuiltInMessage(key, selectedLang == "custom" ? "en" : selectedLang);
            suppressMsgEdit = false;
            refreshMsgPreview();
        };

        cmbLang.SelectionChanged += delegate
        {
            string selLang = cmbLang.SelectedItem != null ? cmbLang.SelectedItem.ToString() : ResolveGuiLanguage(working.Language);
            applyGuiLanguage(selLang);
            int idx = listMsgs.SelectedIndex;
            if (idx >= 0)
            {
                listMsgs.SelectedIndex = -1;
                listMsgs.SelectedIndex = idx;
            }
        };

        txtMsgEditor.TextChanged += delegate
        {
            if (suppressMsgEdit || listMsgs.SelectedItem == null) return;
            working.CustomMessages[listMsgs.SelectedItem.ToString()] = txtMsgEditor.Text;
            refreshMsgPreview();
        };

        btnLoadTemplate.Click += delegate
        {
            string srcLang = cmbLang.SelectedItem != null ? cmbLang.SelectedItem.ToString() : "en";
            if (srcLang == "custom") srcLang = "en";
            foreach (string k in MessageKeys)
                working.CustomMessages[k] = GetBuiltInMessage(k, srcLang);
            cmbLang.SelectedItem = "custom";
            int idx = listMsgs.SelectedIndex;
            listMsgs.SelectedIndex = -1;
            listMsgs.SelectedIndex = idx >= 0 ? idx : 0;
            txtStatus.Text = UiTextFmt("status.templateCopied", currentGuiLang, srcLang);
        };

        btnResetTexts.Click += delegate
        {
            working.CustomMessages.Clear();
            int idx = listMsgs.SelectedIndex;
            listMsgs.SelectedIndex = -1;
            listMsgs.SelectedIndex = idx >= 0 ? idx : 0;
            txtStatus.Text = UiText("status.textsReset", currentGuiLang);
        };
        if (listMsgs.Items.Count > 0) listMsgs.SelectedIndex = 0;

        // Tab 4 events
        Action refreshTokenStatus = delegate
        {
            try
            {
                string tokenPath = Path.Combine(GetDataDirectory(), GitHubTokenFileName);
                if (File.Exists(tokenPath))
                {
                    string raw = File.ReadAllText(tokenPath, Encoding.UTF8).Trim();
                    if (raw.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
                    {
                        txtTokenStatus.Text = "🔒 Gespeichert in data\\github_token.txt (Windows DPAPI verschlüsselt)";
                        txtTokenStatus.Foreground = brush(74, 222, 128);
                        return;
                    }
                    if (!string.IsNullOrEmpty(raw))
                    {
                        txtTokenStatus.Text = "⚠️ Klartext in data\\github_token.txt gefunden (wird beim Prüfen migriert)";
                        txtTokenStatus.Foreground = brush(252, 211, 77);
                        return;
                    }
                }
                string envTok = Environment.GetEnvironmentVariable(GitHubTokenEnvVar);
                if (!string.IsNullOrWhiteSpace(envTok))
                {
                    txtTokenStatus.Text = "🌐 Aktiv über Umgebungsvariable " + GitHubTokenEnvVar;
                    txtTokenStatus.Foreground = brush(134, 239, 172);
                    return;
                }
                txtTokenStatus.Text = "Kein Token hinterlegt (nur für private Repos oder höhere API-Limits nötig)";
                txtTokenStatus.Foreground = brush(154, 154, 176);
            }
            catch { }
        };
        try { GetOptionalGitHubToken(); } catch { }
        refreshTokenStatus();

        btnSaveToken.Click += delegate
        {
            string entered = StripControlChars(pwdGitHubToken.Password ?? "").Trim();
            if (string.IsNullOrEmpty(entered))
            {
                MessageBox.Show(win, "Bitte einen gültigen GitHub-Token eingeben (oder 'Entfernen' klicken).", "GitHub-Token", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (SaveSecretFile(GitHubTokenFileName, entered))
            {
                pwdGitHubToken.Password = "";
                refreshTokenStatus();
                txtStatus.Text = "🔒 GitHub-Token DPAPI-verschlüsselt gespeichert.";
            }
            else
            {
                MessageBox.Show(win, "Token konnte nicht gespeichert werden. Details siehe Streamer.bot-Log.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };

        btnClearToken.Click += delegate
        {
            if (SaveSecretFile(GitHubTokenFileName, ""))
            {
                pwdGitHubToken.Password = "";
                refreshTokenStatus();
                txtStatus.Text = "🗑️ GitHub-Token entfernt.";
            }
        };

        Action<string> styleUpdateBanner = delegate (string state)
        {
            if (state == "ok")
            {
                bdUpdBanner.Background = brush(20, 43, 32);
                bdUpdBanner.BorderBrush = brush(34, 197, 94);
                txtUpdBannerVer.Foreground = brush(74, 222, 128);
                txtUpdBannerRemote.Foreground = brush(134, 239, 172);
                txtUpdBannerStatus.Foreground = brush(208, 245, 224);
            }
            else if (state == "outdated")
            {
                bdUpdBanner.Background = brush(46, 22, 27);
                bdUpdBanner.BorderBrush = brush(239, 68, 68);
                txtUpdBannerVer.Foreground = brush(248, 113, 113);
                txtUpdBannerRemote.Foreground = brush(252, 165, 165);
                txtUpdBannerStatus.Foreground = brush(254, 202, 202);
            }
            else
            {
                bdUpdBanner.Background = brush(46, 36, 20);
                bdUpdBanner.BorderBrush = brush(245, 158, 11);
                txtUpdBannerVer.Foreground = brush(252, 211, 77);
                txtUpdBannerRemote.Foreground = brush(252, 211, 77);
                txtUpdBannerStatus.Foreground = brush(253, 230, 138);
            }
        };

        int updateCheckSeq = 0;
        Action<string, bool> runAsyncUpdateCheck = delegate (string selChan, bool showFooterStatus)
        {
            string ch = string.Equals(selChan, "dev", StringComparison.OrdinalIgnoreCase) ? "dev" : "stable";
            int mySeq = ++updateCheckSeq;
            styleUpdateBanner("unknown");
            txtUpdBannerVer.Text = "v" + ScriptVersion + " (" + ch.ToUpperInvariant() + ")";
            txtUpdBannerRemote.Text = "Remote-Version: wird geprüft...";
            txtUpdBannerStatus.Text = "Automatischer Abgleich mit GitHub läuft...";
            if (showFooterStatus) txtStatus.Text = "🔍 Prüfe GitHub (" + ch + ")...";
            btnCheckNow.IsEnabled = false;
            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateCheckResult res = null;
                string errMsg = null;
                try { res = CheckUpdateStatusCore(ch); }
                catch (Exception ex) { errMsg = SanitizeLogText(ex.Message); }
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke(new Action(delegate
                    {
                        if (isWindowClosed || mySeq != updateCheckSeq) return;
                        btnCheckNow.IsEnabled = true;
                        if (res == null || !res.Success)
                        {
                            string errTxt = !string.IsNullOrWhiteSpace(errMsg)
                                ? errMsg
                                : (res != null && !string.IsNullOrWhiteSpace(res.Message) ? SanitizeLogText(res.Message) : "keine Antwort von GitHub");
                            styleUpdateBanner("unknown");
                            txtUpdBannerRemote.Text = "Remote-Version: unbekannt";
                            txtUpdBannerStatus.Text = "Status unbekannt (" + errTxt + ")";
                            if (showFooterStatus) txtStatus.Text = "⚠️ Update-Prüfung fehlgeschlagen: " + errTxt;
                        }
                        else
                        {
                            string rawRemote = (res.RemoteVersion ?? "").Trim();
                            string remoteText = string.IsNullOrEmpty(rawRemote)
                                ? "unbekannt"
                                : (rawRemote.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? rawRemote : ("v" + rawRemote));
                            string _uRemClean = (remoteText ?? "").Trim();
                            if (_uRemClean.StartsWith("vdev-", StringComparison.OrdinalIgnoreCase)) _uRemClean = _uRemClean.Substring(1);
                            bool _uIsDev = (rbChanDev != null && rbChanDev.IsChecked == true) || _uRemClean.StartsWith("dev-", StringComparison.OrdinalIgnoreCase);
                            if (_uIsDev)
                            {
                                string _uRemSha = _uRemClean.StartsWith("dev-", StringComparison.OrdinalIgnoreCase) ? _uRemClean.Substring(4).Trim() : ((_uRemClean.LastIndexOf('(') >= 0 && _uRemClean.LastIndexOf(')') > _uRemClean.LastIndexOf('(') + 1) ? _uRemClean.Substring(_uRemClean.LastIndexOf('(') + 1, _uRemClean.LastIndexOf(')') - _uRemClean.LastIndexOf('(') - 1).Trim() : _uRemClean); if (_uRemSha.Length > 7) _uRemSha = _uRemSha.Substring(0, 7);
                                string _uLocSha = "";
                                try { _uLocSha = (CPH.GetGlobalVar<string>(VarInstalledDevSha, true) ?? "").Trim(); } catch { }
                                _uLocSha = ResolveInstalledDevShaWithFolderFallback(_uLocSha); string _uLocShort = _uLocSha.Length >= 7 ? _uLocSha.Substring(0, 7).ToLowerInvariant() : (_uLocSha.Length > 0 ? _uLocSha.ToLowerInvariant() : "unbekannt");
                                txtUpdBannerVer.Text = "v" + ScriptVersion + " • Commit " + _uLocShort + " (DEV)";
                                txtUpdBannerRemote.Text = "Remote-Version: v" + ScriptVersion + " • Commit " + _uRemSha + " (DEV)";
                            }
                            else
                            {
                                txtUpdBannerVer.Text = "v" + ScriptVersion + " (STABLE)";
                                txtUpdBannerRemote.Text = "Remote-Version: " + (_uRemClean == "unbekannt" || _uRemClean.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? _uRemClean : ("v" + _uRemClean));
                            }
                            if (res.UpdateAvailable)
                            {
                                styleUpdateBanner("outdated");
                                txtUpdBannerStatus.Text = "Update erforderlich! Neue Version auf GitHub verfügbar.";
                                if (showFooterStatus) txtStatus.Text = "🔔 Update verfügbar: " + remoteText;
                            }
                            else
                            {
                                styleUpdateBanner("ok");
                                txtUpdBannerStatus.Text = "Aktuell — du nutzt die neueste Version.";
                                if (showFooterStatus) txtStatus.Text = "✅ Aktuell (" + remoteText + ")";
                            }
                        }
                    }));
                }
                catch { }
            });
        };

        rbChanStable.Checked += delegate
        {
            updateChannelCards();
            if (!suppressChanCheck) runAsyncUpdateCheck("stable", false);
        };
        rbChanDev.Checked += delegate
        {
            updateChannelCards();
            if (!suppressChanCheck) runAsyncUpdateCheck("dev", false);
        };
        runAsyncUpdateCheck(working.UpdateChannel, false);

        btnCheckNow.Click += delegate
        {
            runAsyncUpdateCheck(rbChanDev.IsChecked == true ? "dev" : "stable", true);
        };

        Action saveCurrentSettings = null;

        btnDlUpdate.Click += delegate
        {
            string selChan = rbChanDev.IsChecked == true ? "dev" : "stable";
            UpdateDownloadResult dl = DownloadUpdatePackageCore(selChan, true, false, true);
            txtStatus.Text = dl.Message;
            if (dl.Success)
            {
                if (saveCurrentSettings != null) saveCurrentSettings();
                MessageBox.Show(
                    win,
                    "Update " + dl.TargetVersion + " gespeichert (" + FormatChatSafePath(dl.FilePath, false) + ") & in Zwischenablage kopiert!\n\nIn Streamer.bot: Import → Strg+V → Overwrite Existing → Import.\n\nAlle Einstellungen wurden gespeichert und dieses Fenster wird jetzt automatisch geschlossen, damit der Import in Streamer.bot nicht hängt.",
                    "Update heruntergeladen",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                win.Close();
            }
            else
            {
                MessageBox.Show(win, dl.Message, "Update fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };

        btnRollback.Click += delegate
        {
            MessageBoxResult confirm = MessageBox.Show(
                win,
                "Möchtest du den Update-Kanal auf 'Stable' umstellen und das neueste Stable-Release (update.sb) für den Rollback herunterladen?\n\nNach dem Download in Streamer.bot: Import → Strg+V → Overwrite Existing.",
                "Rollback auf Stable",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            suppressChanCheck = true;
            rbChanStable.IsChecked = true;
            updateChannelCards();
            suppressChanCheck = false;
            working.UpdateChannel = "stable";
            SaveSettingsWithBackup(working, true);
            applyChanBadge("stable");

            UpdateDownloadResult dl = DownloadUpdatePackageCore("stable", true, false, true);
            txtUpdBannerStatus.Text = dl.Message;
            txtStatus.Text = dl.Message;
            if (dl.Success)
            {
                if (saveCurrentSettings != null) saveCurrentSettings();
                MessageBox.Show(
                    win,
                    "Rollback auf " + dl.TargetVersion + " gespeichert (" + FormatChatSafePath(dl.FilePath, false) + ") & in Zwischenablage kopiert!\n\nIn Streamer.bot: Import → Strg+V → Overwrite Existing → Import.\n\nAlle Einstellungen wurden gespeichert und dieses Fenster wird jetzt automatisch geschlossen, damit der Import in Streamer.bot nicht hängt.",
                    "Stable Rollback bereit",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                win.Close();
            }
            else
            {
                MessageBox.Show(win, dl.Message, "Rollback fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };

        btnOpenUpdDir.Click += delegate { OpenDirectoryInExplorer(GetUpdateOutputDirectory()); };

        // Tab 5 events
        btnOpenPluginDir.Click += delegate { OpenDirectoryInExplorer(GetPluginRootDirectory()); };
        btnMigrate.Click += delegate
        {
            if (!HasLegacySettings())
            {
                txtStatus.Text = "Keine alten v2.5.1-Einstellungen vorhanden.";
                MessageBox.Show(win, "Es wurden keine alten v2.5.1-Einstellungen in Streamer.bot gefunden.\nDeine aktuelle settings.json wurde nicht verändert.", "Migration aus v2.5.1", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            BankheistSettings mig = BuildSettingsFromLegacyState();
            SaveSettingsWithBackup(mig, true);
            working = mig.Clone();
            bindToUi(working);
            txtStatus.Text = "v2.5.1-Migration abgeschlossen.";
            MessageBox.Show(win, "Vorhandene v2.5.1-Werte wurden erfolgreich in settings.json übernommen.", "Migration abgeschlossen", MessageBoxButton.OK, MessageBoxImage.Information);
        };
        var liveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        liveTimer.Tick += delegate
        {
            try
            {
                if (tabPanels[4].Visibility == Visibility.Visible)
                    refreshLiveStatus();
            }
            catch { }
        };
        win.Closed += delegate { liveTimer.Stop(); };
        liveTimer.Start();
        btnRunSetup.Click += delegate
        {
            int jt = TryConvertToInt(txtJoinTime.Text, out int pJt) ? Math.Max(1, pJt) : 120;
            int cd = TryConvertToInt(txtCooldown.Text, out int pCd) ? Math.Max(0, pCd) : 600;
            ConfigureTimerInterval(txtJoinTimer.Text.Trim(), jt);
            if (cd > 0) ConfigureTimerInterval(txtCdTimer.Text.Trim(), cd);
            txtStatus.Text = "Timer-Intervalle synchronisiert.";
            MessageBox.Show(win, "Timer-Intervalle wurden in Streamer.bot aktualisiert.", "Setup", MessageBoxButton.OK, MessageBoxImage.Information);
        };
        btnResetCd.Click += delegate
        {
            ResetCooldownInternal(true);
            refreshLiveStatus();
            txtStatus.Text = "Cooldown zurückgesetzt & im Chat gemeldet.";
        };
        btnAbortLobby.Click += delegate
        {
            string res = AbortLobbyAndRefundInternal();
            refreshLiveStatus();
            txtStatus.Text = res;
            MessageBox.Show(win, res, "Lobby abgebrochen", MessageBoxButton.OK, MessageBoxImage.Information);
        };

        // Tab 6: Changelog controls & async GitHub loader
        var btnLogDev = (Button)win.FindName("BtnLogDev");
        var btnLogStable = (Button)win.FindName("BtnLogStable");
        var btnLogRefresh = (Button)win.FindName("BtnLogRefresh");
        var btnLogOpenGitHub = (Button)win.FindName("BtnLogOpenGitHub");
        var txtChangelogMeta = (TextBlock)win.FindName("TxtChangelogMeta");
        var pnlChangelogList = (StackPanel)win.FindName("PnlChangelogList");

        string currentLogMode = string.Equals(working.UpdateChannel, "stable", StringComparison.OrdinalIgnoreCase) ? "stable" : "dev";
        var changelogCache = new Dictionary<string, List<ChangelogEntry>>(StringComparer.OrdinalIgnoreCase);
        bool changelogLoading = false;

        Action<string> styleLogModeButtons = delegate (string mode)
        {
            bool isDevMode = string.Equals(mode, "dev", StringComparison.OrdinalIgnoreCase);
            btnLogDev.Background = isDevMode ? brush(46, 34, 72) : brush(42, 42, 56);
            btnLogDev.BorderBrush = isDevMode ? brush(145, 70, 255) : brush(66, 66, 86);
            btnLogDev.Foreground = isDevMode ? brush(215, 194, 255) : brush(236, 236, 245);

            btnLogStable.Background = !isDevMode ? brush(20, 50, 34) : brush(42, 42, 56);
            btnLogStable.BorderBrush = !isDevMode ? brush(34, 197, 94) : brush(66, 66, 86);
            btnLogStable.Foreground = !isDevMode ? brush(74, 222, 128) : brush(236, 236, 245);
        };

        Action<string, List<ChangelogEntry>, string> renderChangelogEntries = delegate (string mode, List<ChangelogEntry> entries, string err)
        {
            pnlChangelogList.Children.Clear();
            bool isDevMode = string.Equals(mode, "dev", StringComparison.OrdinalIgnoreCase);
            string sourceLabel = isDevMode
                ? (GitHubRepoOwner + "/" + GitHubRepoName + " (Branch: dev)")
                : (GitHubRepoOwner + "/" + GitHubRepoName + " (Releases)");

            if (!string.IsNullOrEmpty(err))
            {
                txtChangelogMeta.Text = "Quelle: " + sourceLabel + "  •  Fehler beim Laden";
                var errCard = new Border
                {
                    Background = brush(54, 25, 31),
                    BorderBrush = brush(142, 42, 54),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12, 10, 12, 10),
                    Child = new TextBlock
                    {
                        Text = "Changelog konnte nicht von GitHub geladen werden: " + err + "\nNutze „Auf GitHub öffnen“, um den Verlauf direkt im Browser anzusehen.",
                        Foreground = brush(255, 180, 180),
                        TextWrapping = TextWrapping.Wrap,
                        FontSize = 12.5
                    }
                };
                pnlChangelogList.Children.Add(errCard);
                return;
            }

            if (entries == null || entries.Count == 0)
            {
                txtChangelogMeta.Text = "Quelle: " + sourceLabel + "  •  Keine Einträge gefunden";
                var emptyTxt = new TextBlock
                {
                    Text = "Keine Einträge in diesem Kanal gefunden.",
                    Foreground = brush(154, 154, 176),
                    Margin = new Thickness(4, 8, 4, 8)
                };
                pnlChangelogList.Children.Add(emptyTxt);
                return;
            }

            txtChangelogMeta.Text = "Quelle: " + sourceLabel + "  •  " + entries.Count + " Einträge  •  Stand: " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

            for (int i = 0; i < entries.Count; i++)
            {
                ChangelogEntry entry = entries[i];
                string entryUrl = entry.Url;

                SolidColorBrush bBg = brush(42, 42, 56);
                SolidColorBrush bBd = brush(78, 78, 102);
                SolidColorBrush bFg = brush(200, 200, 218);

                if (entry.Badge == "FIX")
                {
                    bBg = brush(20, 50, 34);
                    bBd = brush(34, 197, 94);
                    bFg = brush(74, 222, 128);
                }
                else if (entry.Badge == "FEAT")
                {
                    bBg = brush(46, 34, 72);
                    bBd = brush(145, 70, 255);
                    bFg = brush(196, 155, 255);
                }
                else if (entry.Badge == "RELEASE")
                {
                    bBg = brush(58, 43, 18);
                    bBd = brush(180, 116, 9);
                    bFg = brush(251, 191, 36);
                }
                else if (entry.Badge == "IMPROVE")
                {
                    bBg = brush(18, 46, 56);
                    bBd = brush(56, 189, 248);
                    bFg = brush(125, 211, 252);
                }

                var headerDock = new DockPanel { LastChildFill = true };

                var openBtn = new Button
                {
                    Content = "↗ GitHub",
                    Background = brush(34, 34, 46),
                    Foreground = brush(185, 185, 210),
                    BorderBrush = brush(62, 62, 84),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(8, 2, 8, 2),
                    FontSize = 11,
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(openBtn, Dock.Right);
                openBtn.Click += delegate
                {
                    try { Process.Start(new ProcessStartInfo(entryUrl) { UseShellExecute = true }); }
                    catch { }
                };
                headerDock.Children.Add(openBtn);

                var leftMeta = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var badgeBorder = new Border
                {
                    Background = bBg,
                    BorderBrush = bBd,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(6, 1, 6, 1),
                    Margin = new Thickness(0, 0, 8, 0),
                    Child = new TextBlock
                    {
                        Text = entry.Badge,
                        Foreground = bFg,
                        FontSize = 10.5,
                        FontWeight = FontWeights.Bold
                    }
                };
                leftMeta.Children.Add(badgeBorder);

                if (!string.IsNullOrEmpty(entry.RefCode))
                {
                    leftMeta.Children.Add(new TextBlock
                    {
                        Text = entry.RefCode,
                        Foreground = brush(169, 112, 255),
                        FontFamily = new FontFamily("Consolas"),
                        FontSize = 11.5,
                        FontWeight = FontWeights.Bold,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 10, 0)
                    });
                }

                if (!string.IsNullOrEmpty(entry.DateText))
                {
                    leftMeta.Children.Add(new TextBlock
                    {
                        Text = entry.DateText,
                        Foreground = brush(140, 140, 165),
                        FontSize = 11,
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
                headerDock.Children.Add(leftMeta);

                var cardStack = new StackPanel();
                cardStack.Children.Add(headerDock);
                cardStack.Children.Add(new TextBlock
                {
                    Text = entry.Title,
                    Foreground = brush(240, 240, 248),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 6, 0, 0)
                });

                if (!string.IsNullOrEmpty(entry.Details))
                {
                    cardStack.Children.Add(new TextBlock
                    {
                        Text = entry.Details,
                        Foreground = brush(165, 165, 188),
                        FontSize = 11.8,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 4, 0, 0)
                    });
                }

                var itemCard = new Border
                {
                    Background = brush(23, 23, 30),
                    BorderBrush = brush(52, 52, 68),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12, 9, 12, 9),
                    Margin = new Thickness(0, 0, 0, 8),
                    Child = cardStack
                };
                pnlChangelogList.Children.Add(itemCard);
            }
        };

        Action<string, bool> loadChangelog = delegate (string mode, bool forceReload)
        {
            currentLogMode = string.Equals(mode, "stable", StringComparison.OrdinalIgnoreCase) ? "stable" : "dev";
            styleLogModeButtons(currentLogMode);

            if (!forceReload && changelogCache.TryGetValue(currentLogMode, out List<ChangelogEntry> cached))
            {
                renderChangelogEntries(currentLogMode, cached, "");
                return;
            }

            if (changelogLoading)
                return;

            changelogLoading = true;
            btnLogRefresh.IsEnabled = false;
            txtChangelogMeta.Text = "Lade Änderungen von GitHub (" + currentLogMode + ")...";
            pnlChangelogList.Children.Clear();
            pnlChangelogList.Children.Add(new TextBlock
            {
                Text = "⏳ Lade aktuelle Fixes & Commits aus " + GitHubRepoOwner + "/" + GitHubRepoName + "...",
                Foreground = brush(154, 154, 176),
                Margin = new Thickness(4, 10, 4, 10)
            });

            string reqMode = currentLogMode;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string fetchErr;
                List<ChangelogEntry> fetched = FetchRepositoryChangelog(reqMode, out fetchErr);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke(new Action(delegate
                    {
                        changelogLoading = false;
                        btnLogRefresh.IsEnabled = true;
                        if (string.IsNullOrEmpty(fetchErr))
                            changelogCache[reqMode] = fetched;
                        if (string.Equals(currentLogMode, reqMode, StringComparison.OrdinalIgnoreCase))
                            renderChangelogEntries(reqMode, fetched, fetchErr);
                    }));
                }
                catch { }
            });
        };

        styleLogModeButtons(currentLogMode);
        onChangelogTabSelected = delegate { loadChangelog(currentLogMode, false); };
        btnLogDev.Click += delegate { loadChangelog("dev", false); };
        btnLogStable.Click += delegate { loadChangelog("stable", false); };
        btnLogRefresh.Click += delegate { loadChangelog(currentLogMode, true); };
        btnLogOpenGitHub.Click += delegate
        {
            string url = string.Equals(currentLogMode, "dev", StringComparison.OrdinalIgnoreCase) ? GitHubDevCommitsWebUrl : GitHubReleasesWebUrl;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { }
        };

        // Footer events
        btnCancel.Click += delegate { win.Close(); };

        btnDefaults.Click += delegate
        {
            if (MessageBox.Show(win, UiText("dialog.defaultsPrompt", currentGuiLang), UiText("dialog.defaultsTitle", currentGuiLang), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            working = BankheistSettings.CreateDefaults();
            bindToUi(working);
            txtStatus.Text = UiText("status.defaultsLoaded", currentGuiLang);
        };

        saveCurrentSettings = delegate
        {
            if (!TryConvertToLong(txtMinBet.Text, out long minB) || minB < 1) minB = 50;
            if (!TryConvertToLong(txtMaxBet.Text, out long maxB) || maxB < minB) maxB = Math.Max(minB, 2000);
            if (!TryConvertToInt(txtMinPart.Text, out int minP) || minP < 1) minP = 1;
            if (!TryConvertToDouble(txtMult.Text, out double mult) || mult <= 0) mult = 1.8;
            if (!TryConvertToInt(txtJoinTime.Text, out int joinT) || joinT < 1) joinT = 120;
            if (!TryConvertToInt(txtHeistDuration.Text, out int heistDur) || heistDur < 0) heistDur = 0;
            if (!TryConvertToInt(txtGetawayDuration.Text, out int getawayDur) || getawayDur < 0) getawayDur = 0;
            if (!TryConvertToInt(txtCooldown.Text, out int cd) || cd < 0) cd = 600;
            double bonusPerStep = TryConvertToDouble(txtBonusPerStep.Text, out double parsedBonus) ? ClampSurvivalBonus(parsedBonus) : ClampSurvivalBonus(sldBonusPerStep.Value);
            if (!TryConvertToInt(txtBonusStepPlayers.Text, out int bonusStepPlayers) || bonusStepPlayers < 1) bonusStepPlayers = 1;
            if (!TryConvertToInt(txtApiTimeout.Text, out int apiT) || apiT < 1000) apiT = 7000;
            if (!TryConvertToLong(txtDefPts.Text, out long defPts) || defPts < 0) defPts = 1000;

            working.MinBet = minB;
            working.MaxBet = maxB;
            working.MinParticipants = minP;
            working.WinMultiplier = mult;
            working.JoinTime = joinT;
            working.HeistDuration = heistDur;
            working.GetawayDuration = getawayDur;
            working.Cooldown = cd;
            working.ChanceBroadcaster = (int)sldBc.Value;
            working.ChanceMod = (int)sldMod.Value;
            working.ChanceVip = (int)sldVip.Value;
            working.ChanceUser = (int)sldUser.Value;
            working.SurvivalBonusPerStep = bonusPerStep;
            working.SurvivalBonusStepPlayers = bonusStepPlayers;

            working.SoundsEnabled = chkSoundsEnabled.IsChecked == true;
            working.SoundSfxVolume = (int)sldSfxVol.Value;
            working.SoundBgmVolume = (int)sldBgmVol.Value;
            working.SoundStart = (txtSndStart.Text ?? "").Trim().Trim('"');
            working.SoundAbort = (txtSndAbort.Text ?? "").Trim().Trim('"');
            working.SoundSuccess = (txtSndSuccess.Text ?? "").Trim().Trim('"');
            working.SoundPartial = (txtSndPartial.Text ?? "").Trim().Trim('"');
            working.SoundFailed = (txtSndFailed.Text ?? "").Trim().Trim('"');
            working.SoundBgmWaiting = (txtSndBgmWaiting.Text ?? "").Trim().Trim('"');
            working.SoundBgmHeist = (txtSndBgmHeist.Text ?? "").Trim().Trim('"');
            working.SoundBgmGetaway = (txtSndBgmGetaway.Text ?? "").Trim().Trim('"');

            working.PointsSystem = rbPtsSe.IsChecked == true ? "streamelements" : "streamerbot";
            working.WordPoints = (txtWordPoints.Text ?? "").Trim();
            working.PointsApiTimeoutMs = apiT;
            working.PointsVariable = string.IsNullOrWhiteSpace(txtPtsVar.Text) ? "points" : txtPtsVar.Text.Trim();
            working.DefaultPoints = defPts;
            working.StreamElementsChannelId = (txtSeChan.Text ?? "").Trim();

            working.Language = cmbLang.SelectedItem != null ? cmbLang.SelectedItem.ToString() : DetectSystemLanguage();
            working.UpdateChannel = rbChanDev.IsChecked == true ? "dev" : "stable";
            working.CheckForUpdates = chkAutoUpd.IsChecked == true;
            working.UpdateNotifyChat = chkNotifyChat.IsChecked == true;

            working.JoinTimerId = (txtJoinTimer.Text ?? "").Trim();
            working.CooldownTimerId = (txtCdTimer.Text ?? "").Trim();
            working.DebugApiErrors = chkDebug.IsChecked == true;

            // Save JWT strictly in separate local file (never in settings.json)
            SaveStreamElementsJwt(getCurrentJwt());

            if (SaveSettingsWithBackup(working, true))
            {
                ConfigureTimerInterval(working.JoinTimerId, working.JoinTime);
                if (working.Cooldown > 0) ConfigureTimerInterval(working.CooldownTimerId, working.Cooldown);

                applyChanBadge(working.UpdateChannel);
                applyGuiLanguage(working.Language);
                txtUpdBannerVer.Text = $"v{ScriptVersion} ({working.UpdateChannel.ToUpperInvariant()})";
                txtStatus.Text = UiTextFmt("status.saved", currentGuiLang, DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            }
            else
            {
                MessageBox.Show(win, UiText("dialog.saveErrorMsg", currentGuiLang), UiText("dialog.saveErrorTitle", currentGuiLang), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };
        btnSave.Click += delegate { saveCurrentSettings(); };

        return win;
    }

    private string ResolveInstalledDevShaWithFolderFallback(string rawSha)
    {
        string s = (rawSha ?? "").Trim().ToLowerInvariant();
        if (s.StartsWith("dev-", StringComparison.Ordinal)) s = s.Substring(4).Trim();
        if (string.IsNullOrEmpty(s))
        {
            try
            {
                string updDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plugins", GitHubRepoName, "updates");
                if (Directory.Exists(updDir))
                {
                    string latestDir = null;
                    DateTime latestWt = DateTime.MinValue;
                    string[] dirs = Directory.GetDirectories(updDir, "dev-*");
                    for (int di = 0; di < dirs.Length; di++)
                    {
                        DateTime wt = Directory.GetLastWriteTimeUtc(dirs[di]);
                        if (wt > latestWt) { latestWt = wt; latestDir = Path.GetFileName(dirs[di]); }
                    }
                    if (!string.IsNullOrEmpty(latestDir) && latestDir.Length > 4)
                        s = latestDir.Substring(4).Trim().ToLowerInvariant();
                }
            }
            catch { }
        }
        return s.Length > 7 ? s.Substring(0, 7) : s;
    }

    // -------------------------------------------------------------------------
    // Responsives Masonry-Kachel-Panel (3 -> 2 -> 1 Spalte, 100% Height)
    // -------------------------------------------------------------------------
    private sealed class MasonryPanel : Panel
    {
        public double MinColumnWidth { get; set; }
        public int MaxColumns { get; set; }
        public double Spacing { get; set; }

        public MasonryPanel()
        {
            MinColumnWidth = 340.0;
            MaxColumns = 3;
            Spacing = 14.0;
        }

        private int GetColumnCount(double availableWidth, int visibleCount)
        {
            int maxAllowed = MaxColumns < 1 ? 1 : MaxColumns;
            if (visibleCount > 0 && visibleCount < maxAllowed)
                maxAllowed = visibleCount;
            if (double.IsInfinity(availableWidth) || double.IsNaN(availableWidth) || availableWidth <= 0)
                return maxAllowed;
            double step = (MinColumnWidth > 1.0 ? MinColumnWidth : 340.0) + Spacing;
            int cols = (int)Math.Floor((availableWidth + Spacing) / step);
            if (cols < 1) cols = 1;
            if (cols > maxAllowed) cols = maxAllowed;
            return cols;
        }

        private static int FindShortestColumn(double[] heights)
        {
            int best = 0;
            double bestVal = heights[0];
            for (int i = 1; i < heights.Length; i++)
            {
                if (heights[i] < bestVal) { bestVal = heights[i]; best = i; }
            }
            return best;
        }

        private static double FindMaxHeight(double[] heights)
        {
            double maxVal = 0.0;
            for (int i = 0; i < heights.Length; i++)
                if (heights[i] > maxVal) maxVal = heights[i];
            return maxVal;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            int visibleCount = 0;
            for (int i = 0; i < InternalChildren.Count; i++)
                if (InternalChildren[i].Visibility != Visibility.Collapsed) visibleCount++;

            int cols = GetColumnCount(availableSize.Width, visibleCount);
            bool infW = double.IsInfinity(availableSize.Width) || double.IsNaN(availableSize.Width);
            double colWidth = infW ? MinColumnWidth : Math.Floor((availableSize.Width - Spacing * (cols - 1)) / cols);
            if (colWidth < 120.0) colWidth = 120.0;

            double[] colHeights = new double[cols];
            for (int i = 0; i < InternalChildren.Count; i++)
            {
                UIElement child = InternalChildren[i];
                if (child.Visibility == Visibility.Collapsed) continue;
                child.Measure(new Size(colWidth, double.PositiveInfinity));
                int shortest = FindShortestColumn(colHeights);
                if (colHeights[shortest] > 0.0) colHeights[shortest] += Spacing;
                colHeights[shortest] += child.DesiredSize.Height;
            }

            double totalW = infW ? cols * colWidth + Spacing * (cols - 1) : availableSize.Width;
            return new Size(totalW, FindMaxHeight(colHeights));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            int visibleCount = 0;
            for (int i = 0; i < InternalChildren.Count; i++)
                if (InternalChildren[i].Visibility != Visibility.Collapsed) visibleCount++;

            int cols = GetColumnCount(finalSize.Width, visibleCount);
            double colWidth = Math.Floor((finalSize.Width - Spacing * (cols - 1)) / cols);
            if (colWidth < 120.0) colWidth = 120.0;

            var colItems = new List<UIElement>[cols];
            for (int c = 0; c < cols; c++) colItems[c] = new List<UIElement>();

            double[] colHeights = new double[cols];
            for (int i = 0; i < InternalChildren.Count; i++)
            {
                UIElement child = InternalChildren[i];
                if (child.Visibility == Visibility.Collapsed) continue;
                int shortest = FindShortestColumn(colHeights);
                if (colHeights[shortest] > 0.0) colHeights[shortest] += Spacing;
                colHeights[shortest] += child.DesiredSize.Height;
                colItems[shortest].Add(child);
            }

            double maxColHeight = FindMaxHeight(colHeights);
            double targetHeight = maxColHeight;
            if (!double.IsInfinity(finalSize.Height) && !double.IsNaN(finalSize.Height) && finalSize.Height > targetHeight)
                targetHeight = finalSize.Height;

            for (int c = 0; c < cols; c++)
            {
                List<UIElement> list = colItems[c];
                if (list.Count == 0) continue;
                double x = c * (colWidth + Spacing);
                double y = 0.0;
                double extra = targetHeight - colHeights[c];
                if (extra < 0.0) extra = 0.0;

                for (int k = 0; k < list.Count; k++)
                {
                    UIElement child = list[k];
                    double h = child.DesiredSize.Height;
                    if (k == list.Count - 1) h += extra;
                    child.Arrange(new Rect(x, y, colWidth, h));
                    y += h + Spacing;
                }
            }

            return new Size(finalSize.Width, targetHeight);
        }
    }

    private static MasonryPanel ConvertContainerToMasonry(FrameworkElement container, double minColumnWidth = 340.0, int maxColumns = 3, double spacing = 14.0)
    {
        if (container == null) return null;
        Panel sourcePanel = container as Panel;
        ScrollViewer targetSv = container as ScrollViewer;
        if (targetSv != null)
            sourcePanel = targetSv.Content as Panel;
        if (sourcePanel == null) return null;

        var rawItems = new List<UIElement>();
        for (int i = 0; i < sourcePanel.Children.Count; i++)
            rawItems.Add(sourcePanel.Children[i]);
        sourcePanel.Children.Clear();

        var cards = new List<UIElement>();
        for (int i = 0; i < rawItems.Count; i++)
        {
            StackPanel sp = rawItems[i] as StackPanel;
            if (sp != null && sp.Children.Count > 0)
            {
                bool allBorders = true;
                for (int j = 0; j < sp.Children.Count; j++)
                    if (!(sp.Children[j] is Border)) { allBorders = false; break; }
                if (allBorders)
                {
                    var sub = new List<UIElement>();
                    for (int j = 0; j < sp.Children.Count; j++) sub.Add(sp.Children[j]);
                    sp.Children.Clear();
                    cards.AddRange(sub);
                    continue;
                }
            }
            cards.Add(rawItems[i]);
        }

        var masonry = new MasonryPanel
        {
            MinColumnWidth = minColumnWidth,
            MaxColumns = maxColumns,
            Spacing = spacing,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0, 0, 4, 8)
        };

        for (int i = 0; i < cards.Count; i++)
        {
            FrameworkElement fe = cards[i] as FrameworkElement;
            if (fe != null)
            {
                fe.Width = double.NaN;
                fe.VerticalAlignment = VerticalAlignment.Stretch;
                fe.Margin = new Thickness(0);
            }
            masonry.Children.Add(cards[i]);
        }

        if (targetSv != null)
        {
            targetSv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            targetSv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            targetSv.Content = masonry;
            return masonry;
        }

        Grid hostGrid = container as Grid;
        if (hostGrid != null)
        {
            hostGrid.ColumnDefinitions.Clear();
            hostGrid.RowDefinitions.Clear();
            var sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = masonry
            };
            hostGrid.Children.Add(sv);
        }
        return masonry;
    }
}

using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Octokit;
using OpenTabletDriver.Plugin;

namespace OpenTabletDriver.Desktop.Updater
{
    public abstract partial class GitHubUpdater : Updater
    {
        static private readonly string _binaryDirectory = BinaryDirectoryRegex().Match(AppContext.BaseDirectory) switch
        {
            { Success: true } match => match.Groups[1].ToString(),
            _ => AppContext.BaseDirectory
        };
        private readonly IGitHubClient _github;

        protected GitHubUpdater(Version currentVersion, AppInfo appInfo, IGitHubClient client)
            : base(currentVersion, _binaryDirectory, appInfo.AppDataDirectory, appInfo.BackupDirectory)
        {
            _github = client;
        }

        protected abstract Task<Update> Download(Release release, Version version);

        protected override async Task<UpdateInfo?> CheckForUpdatesCore(CancellationToken ct = default)
        {
            try
            {
                var release = await _github.Repository.Release.GetLatest("OpenTabletDriver", "OpenTabletDriver");
                var version = new Version(release!.TagName[1..]); // remove `v` from `vW.X.Y.Z

                return new UpdateInfo(async () => await Download(release, version))
                {
                    Version = version
                };
            }
            catch (Exception ex)
            {
                Log.Write(nameof(GitHubUpdater), $"Failed to check for updates: {ex}", LogLevel.Error);
                return null;
            }
        }

        [GeneratedRegex("^(.*)/[^/]+\\.app/Contents/MacOS/?$", RegexOptions.IgnoreCase, "en-US")]
        private static partial Regex BinaryDirectoryRegex();
    }
}

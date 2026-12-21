using Microsoft.Extensions.Logging;
using System;

namespace Soenneker.GitHub.Repositories.Discussions;

internal static class GitHubRepositoriesDiscussionsLog
{
    internal static readonly Action<ILogger, string?, string?, Exception?> Add =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Adding discussion to repo ({owner}/{repo}) ...");

    internal static readonly Action<ILogger, string?, string?, Exception?> Added =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Discussion added successfully to repo ({owner}/{repo}).");

    internal static readonly Action<ILogger, string?, Exception?> ListOwner =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting all discussions for owner ({owner}) ...");

    internal static readonly Action<ILogger, string?, string?, Exception?> List =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Getting all discussions for repo ({owner}/{repo}) ...");

    internal static readonly Action<ILogger, int, string?, string?, Exception?> Listed =
        LoggerMessage.Define<int, string?, string?>(LogLevel.Information, default, "Retrieved {Count} discussions from repo ({owner}/{repo}).");

    internal static readonly Action<ILogger, string?, string?, Exception?> DeleteAll =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Deleting all discussions from repo ({owner}/{repo}) ...");

    internal static readonly Action<ILogger, string?, string?, Exception?> DeletedAll =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "All discussions deleted from repo ({owner}/{repo}).");

    internal static readonly Action<ILogger, int, string?, string?, Exception?> Delete =
        LoggerMessage.Define<int, string?, string?>(LogLevel.Information, default, "Deleting discussion #{discussionNumber} from repo ({owner}/{repo}) ...");

    internal static readonly Action<ILogger, int, string?, string?, Exception?> Deleted =
        LoggerMessage.Define<int, string?, string?>(LogLevel.Information, default, "Discussion #{discussionNumber} deleted successfully from repo ({owner}/{repo}).");
}

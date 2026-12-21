using System;
using System.Text.Json;
using System.Net.Http.Headers;
using Soenneker.GitHub.Repositories.Discussions.Abstract;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Threading;
using Microsoft.Extensions.Logging;
using Soenneker.Extensions.HttpClient;
using Soenneker.Extensions.String;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;
using Soenneker.GitHub.Client.Http.Abstract;
using Soenneker.GitHub.OpenApiClient.Models;
using Soenneker.GitHub.Repositories.Abstract;
using Soenneker.GitHub.Repositories.Discussions.Dtos;
using Soenneker.Utils.Random;

namespace Soenneker.GitHub.Repositories.Discussions;

public class GitHubRepositoriesDiscussionsUtil : IGitHubRepositoriesDiscussionsUtil
{
    private readonly ILogger<GitHubRepositoriesDiscussionsUtil> _logger;
    private readonly IGitHubHttpClient _gitHubHttpClient;
    private readonly IGitHubRepositoriesUtil _gitHubRepositoriesUtil;

    public GitHubRepositoriesDiscussionsUtil(ILogger<GitHubRepositoriesDiscussionsUtil> logger, IGitHubHttpClient gitHubHttpClient,
        IGitHubRepositoriesUtil gitHubRepositoriesUtil)
    {
        _logger = logger;
        _gitHubHttpClient = gitHubHttpClient;
        _gitHubRepositoriesUtil = gitHubRepositoriesUtil;
    }

    public async ValueTask Add(string owner, string name, GitHubDiscussion discussion, CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesDiscussionsLog.Add(_logger, owner, name, null);

        var url = $"repos/{owner}/{name}/discussions";

        HttpClient client = await _gitHubHttpClient.Get(cancellationToken).NoSync();

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        var payload = new CreateDiscussionRequest(discussion.Title, discussion.Body, discussion.Category.Id);
        request.Content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(payload, AotJsonContext.Default.CreateDiscussionRequest));
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };

        (bool successful, HttpResponseMessage? response) = await client.TrySend(request, _logger, cancellationToken).NoSync();
        using (response)
        {
            if (!successful)
            {
                if (response != null)
                {
                    string errorContent = await response.Content.ReadAsStringAsync(cancellationToken).NoSync();
                    _logger.LogError("Failed to add discussion: {StatusCode} - {ErrorContent}", response.StatusCode, errorContent);
                    response.EnsureSuccessStatusCode();
                }

                throw new HttpRequestException("GitHub discussion creation failed without an HTTP response.");
            }
        }

        GitHubRepositoriesDiscussionsLog.Added(_logger, owner, name, null);
    }

    public async ValueTask<List<GitHubDiscussion>> GetAllForOwner(string owner, string? state = null, DateTime? startAt = null, DateTime? endAt = null,
        CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesDiscussionsLog.ListOwner(_logger, owner, null);

        List<MinimalRepository> allRepos = await _gitHubRepositoriesUtil.GetAllForOwner(owner, startAt, endAt, cancellationToken).NoSync();

        List<GitHubDiscussion>? allDiscussions = null;
        foreach (MinimalRepository repo in allRepos)
        {
            if (!repo.HasDiscussions.GetValueOrDefault())
                continue;

            if (repo.Name is not { Length: > 0 } repoName)
                continue;

            List<GitHubDiscussion> discussions = await GetAll(owner, repoName, state, false, cancellationToken).NoSync();

            if (discussions.Count is not 0)
            {
                if (allDiscussions is null) allDiscussions = discussions;
                else allDiscussions.AddRange(discussions);
            }

            await RandomUtil.Delay(50, 200, null, cancellationToken).NoSync();
        }

        return allDiscussions ?? [];
    }

    public ValueTask<List<GitHubDiscussion>> GetAll(string owner, string name, string? state = null, bool log = true,
        CancellationToken cancellationToken = default) =>
        GetAllCore(owner, name, state, log, null, cancellationToken);

    private async ValueTask<List<GitHubDiscussion>> GetAllCore(string owner, string name, string? state, bool log, HttpClient? client, CancellationToken cancellationToken)
    {
        GitHubRepositoriesDiscussionsLog.List(_logger, owner, name, null);

        const int perPage = 100;
        bool filter = state.HasContent();
        List<GitHubDiscussion>? discussions = null;
        var page = 1;

        client ??= await _gitHubHttpClient.Get(cancellationToken).NoSync();

        while (true)
        {
            var url = $"repos/{owner}/{name}/discussions?per_page={perPage}&page={page}";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            (List<GitHubDiscussion>? items, bool hasNext) = await ReadPage(client, request, cancellationToken).NoSync();
            if (items is not { Count: > 0 })
                break;

            int count = items.Count;
            if (filter)
            {
                foreach (GitHubDiscussion discussion in items)
                    if (string.Equals(discussion.State, state, StringComparison.OrdinalIgnoreCase))
                        (discussions ??= []).Add(discussion);
            }
            else if (discussions is null)
                discussions = items;
            else
                discussions.AddRange(items);

            if (count < perPage && !hasNext)
                break;

            page++;
        }

        discussions ??= [];
        if (log)
            GitHubRepositoriesDiscussionsLog.Listed(_logger, discussions.Count, owner, name, null);

        return discussions;
    }

    private async ValueTask<(List<GitHubDiscussion>? Items, bool HasNext)> ReadPage(HttpClient client, HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken).NoSync();
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("HTTP request ({uri}) returned status {statusCode}", request.RequestUri, response.StatusCode);
                return default;
            }
            List<GitHubDiscussion>? items = await response.Content.ReadFromJsonAsync(AotJsonContext.Get<List<GitHubDiscussion>>(), cancellationToken).NoSync();
            if (response.Headers.NonValidated.TryGetValues("Link", out var links))
            {
                foreach (string link in links)
                    if (link.Contains("rel=\"next\"", StringComparison.OrdinalIgnoreCase))
                        return (items, true);
            }

            return (items, false);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("HTTP request to {uri} was canceled.", request.RequestUri);
            return default;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read a discussion page from {uri}", request.RequestUri);
            return default;
        }
    }

    public async ValueTask DeleteAll(string owner, string name, CancellationToken cancellationToken = default)
    {
        GitHubRepositoriesDiscussionsLog.DeleteAll(_logger, owner, name, null);

        HttpClient client = await _gitHubHttpClient.Get(cancellationToken).NoSync();
        List<GitHubDiscussion> discussions = await GetAllCore(owner, name, null, true, client, cancellationToken).NoSync();

        foreach (GitHubDiscussion discussion in discussions)
        {
            await DeleteCore(client, owner, name, discussion.Number, cancellationToken).NoSync();
        }

        GitHubRepositoriesDiscussionsLog.DeletedAll(_logger, owner, name, null);
    }

    public ValueTask Delete(string owner, string name, int discussionNumber, CancellationToken cancellationToken = default) =>
        DeleteCore(null, owner, name, discussionNumber, cancellationToken);

    private async ValueTask DeleteCore(HttpClient? client, string owner, string name, int discussionNumber, CancellationToken cancellationToken)
    {
        GitHubRepositoriesDiscussionsLog.Delete(_logger, discussionNumber, owner, name, null);

        var url = $"repos/{owner}/{name}/discussions/{discussionNumber}";

        using var request = new HttpRequestMessage(HttpMethod.Delete, url);

        client ??= await _gitHubHttpClient.Get(cancellationToken).NoSync();

        using HttpResponseMessage response = await client.SendAsync(request, cancellationToken).NoSync();

        if (!response.IsSuccessStatusCode)
        {
            string errorContent = await response.Content.ReadAsStringAsync(cancellationToken).NoSync();
            _logger.LogError("Failed to delete discussion #{discussionNumber}: {StatusCode} - {ErrorContent}", discussionNumber, response.StatusCode,
                errorContent);
            response.EnsureSuccessStatusCode();
        }

        GitHubRepositoriesDiscussionsLog.Deleted(_logger, discussionNumber, owner, name, null);
    }
}

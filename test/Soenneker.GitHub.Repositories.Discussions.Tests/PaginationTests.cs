using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;

namespace Soenneker.GitHub.Repositories.Discussions.Tests;

public sealed class PaginationTests
{
    [Test]
    public async Task DeleteAllUsesOneClientAndPreservesOrder()
    {
        using var handler = new PageHandler("""[{"number":1},{"number":2}]""");
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://github.test/") };
        using var provider = new PageClient(http);
        var util = new GitHubRepositoriesDiscussionsUtil(NullLogger<GitHubRepositoriesDiscussionsUtil>.Instance, provider, null!);
        await util.DeleteAll("owner", "repo");
        if (provider.Gets != 1 || handler.Requests != 3 || handler.Deletes != 2)
            throw new InvalidOperationException("Unexpected client, page or deletion count.");
    }

    [Test]
    public async Task FollowNextLinkAfterShortFilteredPage()
    {
        using var handler = new PageHandler("""[{"number":1,"state":"open"}]""", """[{"number":2,"state":"closed"}]""") { LinkNext = true };
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://github.test/") };
        using var provider = new PageClient(http);
        var util = new GitHubRepositoriesDiscussionsUtil(NullLogger<GitHubRepositoriesDiscussionsUtil>.Instance, provider, null!);
        var items = await util.GetAll("owner", "repo", "CLOSED");
        if (items.Count != 1 || items[0].Number != 2 || handler.Requests != 2)
            throw new InvalidOperationException("Incorrect discussion pagination.");
    }
}

using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.GitHub.Repositories.Discussions.Tests;

internal sealed class PageHandler(params string[] pages) : HttpMessageHandler
{
    internal int Requests { get; private set; }
    internal int Reads { get; private set; }
    internal int Deletes { get; private set; }
    internal bool LinkNext { get; init; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests++;
        string json;
        if (request.Method == HttpMethod.Get)
        {
            string query = request.RequestUri!.Query;
            if (Reads >= pages.Length || !(query.Contains($"?page={Reads + 1}", StringComparison.Ordinal) ||
                                          query.Contains($"&page={Reads + 1}", StringComparison.Ordinal)))
                throw new InvalidOperationException("Unexpected page request.");
            json = pages[Reads++];
        }
        else if (request.Method == HttpMethod.Delete && Reads == pages.Length && request.RequestUri!.AbsolutePath.EndsWith($"/{Deletes + 1}", StringComparison.Ordinal))
        {
            Deletes++;
            json = "{}";
        }
        else
            throw new InvalidOperationException("Unexpected request or deletion order.");

        var response = new HttpResponseMessage { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        if (LinkNext && Reads < pages.Length)
            response.Headers.TryAddWithoutValidation("Link", "<https://github.test/?page=2>; rel=\"next\"");
        return Task.FromResult(response);
    }
}

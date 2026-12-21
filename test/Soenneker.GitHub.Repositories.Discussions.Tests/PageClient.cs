using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.GitHub.Client.Http.Abstract;

namespace Soenneker.GitHub.Repositories.Discussions.Tests;

internal sealed class PageClient(HttpClient client) : IGitHubHttpClient
{
    internal int Gets { get; private set; }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        Gets++;
        return new(client);
    }

    public ValueTask<HttpClient> GetForUpload(CancellationToken cancellationToken = default) => new(client);
    public void Dispose() { }
    public ValueTask DisposeAsync() => default;
}

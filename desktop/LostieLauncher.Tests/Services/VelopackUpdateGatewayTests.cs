using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Velopack.Locators;

namespace LostieLauncher.Tests.Services;

public sealed class VelopackUpdateGatewayTests : IDisposable
{
    private const string FeedFile = "releases.win.json";
    private const string PackageFile = "Test-2.0.0-full.nupkg";

    private static readonly TimeSpan TestDeadline = TimeSpan.FromSeconds(20);
    private static readonly byte[] Package = [.. Enumerable.Range(0, 1500).Select(i => (byte)i)];

    private readonly TempDirectoryFixture _temp = new("update-gateway");
    private readonly LocalServer _server = new();
    private readonly IUpdateNotifier _notifier = Substitute.For<IUpdateNotifier>();

    public VelopackUpdateGatewayTests()
    {
        var feed = $$"""
            { "Assets": [ { "PackageId": "Test", "Version": "2.0.0", "Type": "Full", "FileName": "{{PackageFile}}", "Size": {{Package.Length}},
                "SHA1": "{{Convert.ToHexString(SHA1.HashData(Package))}}", "SHA256": "{{Convert.ToHexString(SHA256.HashData(Package))}}" } ] }
            """;
        _server.Respond(FeedFile, Encoding.UTF8.GetBytes(feed));
        _server.Respond(PackageFile, Package);
    }

    public void Dispose()
    {
        _server.Dispose();
        _temp.Dispose();
    }

    private UpdateService CreateSut(TimeSpan? checkTimeout = null, TimeSpan? inactivityTimeout = null)
    {
        var options = new UpdateOptions(_server.Url, $"{_server.Url}minimum-version.json");
        options = options with
        {
            CheckTimeout = checkTimeout ?? options.CheckTimeout,
            DownloadInactivityTimeout = inactivityTimeout ?? options.DownloadInactivityTimeout
        };
        var gateway = new VelopackUpdateGateway(options, new TestVelopackLocator("Test", "1.0.0", _temp.Path, null, null, _temp.Combine("Update.exe"), "win"));
        return new UpdateService(gateway, _notifier, Substitute.For<IMinimumVersionService>(), new GlobalViewModel(new SynchronousUiDispatcher()));
    }

    [Theory]
    [InlineData(FeedFile, null)]
    [InlineData(FeedFile, 10)]
    [InlineData(PackageFile, null)]
    [InlineData(PackageFile, 700)]
    public async Task CheckForUpdates_WhenTheServerStopsResponding_FailsAndLetsALaterCheckSucceed(string file, int? bytesBeforeStalling)
    {
        var timeout = TimeSpan.FromMilliseconds(500);
        var sut = file == FeedFile ? CreateSut(checkTimeout: timeout) : CreateSut(inactivityTimeout: timeout);
        var closedByClient = _server.StallOnce(file, bytesBeforeStalling);

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: true).WaitAsync(TestDeadline);

        _notifier.Received(1).NotifyCheckFailed();
        _notifier.DidNotReceive().PromptApply(Arg.Any<string>());
        await closedByClient.WaitAsync(TestDeadline);
        _server.RequestsFor(file).ShouldBe(1);

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: true).WaitAsync(TestDeadline);

        _notifier.Received(1).NotifyCheckFailed();
        _notifier.Received(1).PromptApply("2.0.0");
        File.ReadAllBytes(_temp.Combine(PackageFile)).ShouldBe(Package);
    }

    [Fact]
    public async Task CheckForUpdates_WhenTheDownloadIsSlowButAdvances_CompletesPastTheInactivityTimeout()
    {
        _server.Respond(PackageFile, Package, chunkSize: 100, chunkDelay: TimeSpan.FromMilliseconds(100));
        var sut = CreateSut(inactivityTimeout: TimeSpan.FromSeconds(1));

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: true).WaitAsync(TestDeadline);

        _notifier.DidNotReceive().NotifyCheckFailed();
        _notifier.Received(1).PromptApply("2.0.0");
        File.ReadAllBytes(_temp.Combine(PackageFile)).ShouldBe(Package);
    }

    [Fact]
    public async Task CheckForUpdates_AfterDeclining_OffersTheDownloadedPackageAgainWithoutFetchingIt()
    {
        _notifier.PromptApply("2.0.0").Returns(false);
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: true).WaitAsync(TestDeadline);
        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: true).WaitAsync(TestDeadline);

        _notifier.Received(2).PromptApply("2.0.0");
        _notifier.DidNotReceive().NotifyCheckFailed();
        _server.RequestsFor(PackageFile).ShouldBe(1);
    }

    [Fact]
    public async Task CopyAsync_WhenWritingTakesLongerThanTheInactivityTimeout_CompletesTheCopy()
    {
        using var watchdog = new CancellationTokenSource();
        using var content = new MemoryStream(Package);
        using var destination = new SlowWriteStream(TimeSpan.FromSeconds(1));

        await VelopackUpdateGateway.CopyAsync(content, destination, watchdog, TimeSpan.FromMilliseconds(200), CancellationToken.None);

        destination.ToArray().ShouldBe(Package);
    }

    private sealed class SlowWriteStream(TimeSpan delay) : MemoryStream
    {
        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(delay, cancellationToken);
            await base.WriteAsync(buffer, cancellationToken);
        }
    }

    private sealed class LocalServer : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly Lock _sync = new();
        private readonly Dictionary<string, Func<NetworkStream, Task>> _responses = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _requests = [];

        public LocalServer()
        {
            _listener.Start();
            Url = $"http://{_listener.LocalEndpoint}/";
            _ = AcceptAsync();
        }

        public string Url { get; }

        public int RequestsFor(string file)
        {
            lock (_sync) return _requests.Count(request => request.Equals(file, StringComparison.OrdinalIgnoreCase));
        }

        public void Respond(string file, byte[] body, int? chunkSize = null, TimeSpan chunkDelay = default) => SetResponse(file, async stream =>
        {
            await stream.WriteAsync(HeadersFor(body.Length));
            foreach (var chunk in body.Chunk(chunkSize ?? body.Length))
            {
                await Task.Delay(chunkDelay);
                await stream.WriteAsync(chunk);
            }
        });

        public Task StallOnce(string file, int? bytesBeforeStalling)
        {
            var closedByClient = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Func<NetworkStream, Task> normalResponse;
            lock (_sync) normalResponse = _responses[file];

            SetResponse(file, async stream =>
            {
                SetResponse(file, normalResponse);
                if (bytesBeforeStalling is int count)
                {
                    await stream.WriteAsync(HeadersFor(count + 1));
                    await stream.WriteAsync(new byte[count]);
                }

                try
                {
                    await stream.ReadExactlyAsync(new byte[1]);
                }
                catch (IOException)
                {
                    closedByClient.SetResult();
                }
            });
            return closedByClient.Task;
        }

        public void Dispose() => _listener.Dispose();

        private static byte[] HeadersFor(int length) => Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Length: {length}\r\nConnection: close\r\n\r\n");

        private void SetResponse(string file, Func<NetworkStream, Task> response)
        {
            lock (_sync) _responses[file] = response;
        }

        private async Task AcceptAsync()
        {
            while (true)
                _ = ServeAsync(await _listener.AcceptTcpClientAsync());
        }

        private async Task ServeAsync(TcpClient client)
        {
            using (client)
            {
                var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                var file = (await reader.ReadLineAsync())!.Split(' ')[1].TrimStart('/').Split('?')[0];
                while (!string.IsNullOrEmpty(await reader.ReadLineAsync()))
                    continue;

                Func<NetworkStream, Task> response;
                lock (_sync)
                {
                    _requests.Add(file);
                    response = _responses[file];
                }

                await response(stream);
            }
        }
    }
}

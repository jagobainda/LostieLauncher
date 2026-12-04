using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.Utils;
using System.Net.Http.Headers;
using System.Text;

namespace LostieLauncher.Tests.Services;

public class DownloadServiceTests : IDisposable
{
    private const string ValidGuid = "11111111-2222-3333-4444-555555555555";

    private readonly TempDirectoryFixture _temp = new("download-service");
    private readonly HttpClientFactoryStub _httpFactory = new();
    private readonly DownloadOptions _options = new(BaseUrl: "https://download.test");

    private DownloadService CreateSut() => new(_httpFactory, _options);

    public void Dispose() => _temp.Dispose();

    private static string ValidConfigContent() => string.Join('\n',
        "sha256=abc",
        "tipo=beta",
        $"juego-principal={ValidGuid}",
        "vers=1.2.3",
        "archivo=game.zip");

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenServerReturnsValidContent_ReturnsSuccessWithParsedConfig()
    {
        _httpFactory.HandlerFor("Content").Respond(req =>
        {
            if (req.RequestUri!.ToString().EndsWith("game.config", StringComparison.Ordinal))
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(ValidConfigContent(), Encoding.UTF8, "text/plain")
                };
            return null;
        });
        var sut = CreateSut();

        var result = await sut.FetchSpecialVersionConfigAsync("ABCD-EFGH-IJKL-MNOP-QRST");

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.Success);
        result.Config.ShouldNotBeNull();
        result.Config!.Tipo.ShouldBe("beta");
        result.Config.Version.ShouldBe("1.2.3");
    }

    [Theory]
    [InlineData(0, true, SpecialVersionConfigOutcome.Success)]
    [InlineData(1, true, SpecialVersionConfigOutcome.InvalidResponse)]
    [InlineData(0, false, SpecialVersionConfigOutcome.Success)]
    [InlineData(1, false, SpecialVersionConfigOutcome.InvalidResponse)]
    public async Task FetchSpecialVersionConfigAsync_WhenResponseReachesByteLimit_RejectsOnlyExcess(
        int excess, bool hasContentLength, SpecialVersionConfigOutcome expected)
    {
        const string key = "ABCD-EFGH-IJKL-MNOP-QRST";
        var payload = Encoding.UTF8.GetBytes(ValidConfigContent().PadRight(64 * 1024 + excess));
        _httpFactory.HandlerFor("Content").Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = hasContentLength
                ? new ByteArrayContent(payload)
                : new StreamContent(new TrickleStream(payload, 4096, TimeSpan.Zero))
        });
        var messages = new List<string>();
        using var capture = Logs.Capture((_, message) => messages.Add(message));

        var result = await CreateSut().FetchSpecialVersionConfigAsync(key);

        result.Outcome.ShouldBe(expected);
        messages.ShouldAllBe(message => !message.Contains(key, StringComparison.Ordinal));
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenServerReturns404_ReturnsNotFound()
    {
        _httpFactory.HandlerFor("Content").RespondWithStatus("game.config", HttpStatusCode.NotFound);
        var sut = CreateSut();

        var result = await sut.FetchSpecialVersionConfigAsync("ABCD-EFGH-IJKL-MNOP-QRST");

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.NotFound);
        result.Config.ShouldBeNull();
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenContentIsUnparsable_ReturnsInvalidResponse()
    {
        _httpFactory.HandlerFor("Content").Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("not a valid config", Encoding.UTF8, "text/plain")
        });
        var sut = CreateSut();

        var result = await sut.FetchSpecialVersionConfigAsync("KEY1");

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.InvalidResponse);
        result.Config.ShouldBeNull();
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenServerReturnsServerError_ReturnsNetworkError()
    {
        _httpFactory.HandlerFor("Content").RespondWithStatus("game.config", HttpStatusCode.InternalServerError);
        var sut = CreateSut();

        var result = await sut.FetchSpecialVersionConfigAsync("KEY1");

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.NetworkError);
        result.Config.ShouldBeNull();
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenRequestThrowsNetworkException_ReturnsNetworkError()
    {
        _httpFactory.HandlerFor("Content").Respond(_ => throw new HttpRequestException("network down"));
        var sut = CreateSut();

        var result = await sut.FetchSpecialVersionConfigAsync("KEY1");

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.NetworkError);
        result.Config.ShouldBeNull();
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenTimeoutFiresWithoutUserCancellation_ReturnsNetworkError()
    {
        _httpFactory.HandlerFor("Content").Respond(_ => throw new TaskCanceledException("timed out"));
        var sut = CreateSut();

        var result = await sut.FetchSpecialVersionConfigAsync("KEY1");

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.NetworkError);
        result.Config.ShouldBeNull();
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenBodyStallsAfterHeaders_ReturnsNetworkError()
    {
        using var body = new ChunkThenBlockStream(Encoding.UTF8.GetBytes(ValidConfigContent()));
        using var handler = new FakeHttpMessageHandler().Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(body)
        });
        using var client = new HttpClient(handler, disposeHandler: false) { Timeout = TimeSpan.FromMilliseconds(500) };
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("Content").Returns(client);
        var sut = new DownloadService(factory, _options);
        using var testDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var result = await sut.FetchSpecialVersionConfigAsync("KEY1", testDeadline.Token);

        body.Blocked.Task.IsCompletedSuccessfully.ShouldBeTrue();
        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.NetworkError);
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenCancellationAlreadyRequested_ReturnsCancelled()
    {
        var sut = CreateSut();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await sut.FetchSpecialVersionConfigAsync("KEY1", cts.Token);

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.Cancelled);
        result.Config.ShouldBeNull();
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_LogsNeverContainSpecialKey_AcrossAllOutcomes()
    {
        const string key = "SECR-1234-ABCD-5678-WXYZ";
        var entries = new List<(string Level, string Line)>();
        using var capture = Logs.Capture((level, line) => entries.Add((level, line)));
        var sut = CreateSut();

        _httpFactory.HandlerFor("Content").Respond(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        await sut.FetchSpecialVersionConfigAsync(key);

        _httpFactory.HandlerFor("Content").Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("invalid", Encoding.UTF8, "text/plain")
        });
        await sut.FetchSpecialVersionConfigAsync(key);

        _httpFactory.HandlerFor("Content").Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(ValidConfigContent(), Encoding.UTF8, "text/plain")
        });
        await sut.FetchSpecialVersionConfigAsync(key);

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await sut.FetchSpecialVersionConfigAsync(key, cts.Token);

        _httpFactory.HandlerFor("Content").Respond(_ => throw new HttpRequestException("network down"));
        await sut.FetchSpecialVersionConfigAsync(key);

        _httpFactory.HandlerFor("Content").Respond(_ => throw new TaskCanceledException("timed out"));
        await sut.FetchSpecialVersionConfigAsync(key);

        entries.ShouldNotBeEmpty();
        entries.ShouldAllBe(entry => !entry.Line.Contains(key, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenExpectedNetworkFailureOccurs_LogsInfoWithoutStackTrace()
    {
        var entries = new List<(string Level, string Line)>();
        using var capture = Logs.Capture((level, line) => entries.Add((level, line)));
        _httpFactory.HandlerFor("Content").Respond(_ => throw new HttpRequestException("network down"));
        var sut = CreateSut();

        var result = await sut.FetchSpecialVersionConfigAsync("ABCD-EFGH-IJKL-MNOP-QRST");

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.NetworkError);
        var entry = entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe("INFO");
        entry.Line.ShouldNotContain("   at ");
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenTimeoutOccurs_LogsInfoWithoutStackTrace()
    {
        var entries = new List<(string Level, string Line)>();
        using var capture = Logs.Capture((level, line) => entries.Add((level, line)));
        _httpFactory.HandlerFor("Content").Respond(_ => throw new TaskCanceledException("timed out"));
        var sut = CreateSut();

        var result = await sut.FetchSpecialVersionConfigAsync("ABCD-EFGH-IJKL-MNOP-QRST");

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.NetworkError);
        var entry = entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe("INFO");
        entry.Line.ShouldNotContain("   at ");
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenUnexpectedExceptionOccurs_LogsError()
    {
        var entries = new List<(string Level, string Line)>();
        using var capture = Logs.Capture((level, line) => entries.Add((level, line)));
        _httpFactory.HandlerFor("Content").Respond(_ => throw new InvalidOperationException("unexpected"));
        var sut = CreateSut();

        var result = await sut.FetchSpecialVersionConfigAsync("ABCD-EFGH-IJKL-MNOP-QRST");

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.NetworkError);
        var entry = entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe("ERROR");
    }

    [Fact]
    public async Task DownloadAsync_WhenServerReturnsContent_WritesFileAndReportsSuccess()
    {
        var payload = "hello world";
        _httpFactory.HandlerFor("Download").Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/octet-stream")
        });
        var dest = Path.Combine(_temp.Path, "out.bin");
        var sut = CreateSut();

        var result = await sut.DownloadAsync("https://download.test/file", dest);

        result.Outcome.ShouldBe(DownloadOutcome.Success);
        File.Exists(dest).ShouldBeTrue();
        File.ReadAllText(dest).ShouldBe(payload);
    }

    [Fact]
    public async Task DownloadAsync_WhenCancelled_ReturnsCancelledOutcome()
    {
        _httpFactory.HandlerFor("Download").Respond(_ =>
        {
            var stream = new BlockingStream();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(stream),
            };
        });
        var dest = Path.Combine(_temp.Path, "cancelled.bin");
        var sut = CreateSut();
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromMilliseconds(50));

        var result = await sut.DownloadAsync("https://download.test/file", dest, ct: cts.Token);

        result.Outcome.ShouldBe(DownloadOutcome.Cancelled);
    }

    [Fact]
    public async Task DownloadAsync_WhenServerKeepsFailing_RetriesAndReturnsFailedOutcome()
    {
        var attempts = 0;
        _httpFactory.HandlerFor("Download").Respond(_ =>
        {
            attempts++;
            return new HttpResponseMessage(HttpStatusCode.InternalServerError);
        });
        var dest = Path.Combine(_temp.Path, "fail.bin");
        var sut = CreateSut();

        var result = await sut.DownloadAsync("https://download.test/file", dest);

        result.Outcome.ShouldBe(DownloadOutcome.Failed);
        attempts.ShouldBeGreaterThanOrEqualTo(2);
        result.ErrorMessage.ShouldBe("Download failed after maximum retries.");
    }

    [Fact]
    public async Task DownloadAsync_WhenFinalizingFileIsDeniedByPermissions_ReturnsPermissionDeniedOutcome()
    {
        var requests = 0;
        _httpFactory.HandlerFor("Download").Respond(_ =>
        {
            requests++;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("payload", Encoding.UTF8, "application/octet-stream")
            };
        });
        var dest = Path.Combine(_temp.Path, "occupied");
        Directory.CreateDirectory(dest);
        var sut = CreateSut();

        var result = await sut.DownloadAsync("https://download.test/file", dest);

        result.Outcome.ShouldBe(DownloadOutcome.PermissionDenied);
        result.ErrorMessage.ShouldBeNull();
        requests.ShouldBe(1);
    }

    [Fact]
    public async Task DownloadAsync_WhenTheDestinationIsBrieflyHeldOpenByAnotherProcess_StillFinalizesTheDownload()
    {
        _httpFactory.HandlerFor("Download").Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("payload", Encoding.UTF8, "application/octet-stream")
        });
        var dest = Path.Combine(_temp.Path, "held-open.bin");
        File.WriteAllText(dest, "previous");
        var holder = new FileStream(dest, FileMode.Open, FileAccess.Read, FileShare.None);
        using var release = new Timer(_ => holder.Dispose(), null, TimeSpan.FromMilliseconds(20), Timeout.InfiniteTimeSpan);
        var sut = new DownloadService(_httpFactory, _options, TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(50));

        var result = await sut.DownloadAsync(DownloadUrl, dest);

        result.Outcome.ShouldBe(DownloadOutcome.Success);
        File.ReadAllText(dest).ShouldBe("payload");
        File.Exists(dest + ".part").ShouldBeFalse();
    }

    [Fact]
    public async Task DownloadAsync_WhenStreamStallsWithoutUserCancellation_TripsInactivityWatchdogAndFails()
    {
        var attempts = 0;
        _httpFactory.HandlerFor("Download").Respond(_ =>
        {
            attempts++;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new BlockingStream()) };
        });
        var dest = Path.Combine(_temp.Path, "stalled.bin");
        var sut = new DownloadService(_httpFactory, _options, TimeSpan.FromMilliseconds(50));

        var result = await sut.DownloadAsync(DownloadUrl, dest);

        result.Outcome.ShouldBe(DownloadOutcome.Failed);
        attempts.ShouldBeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task DownloadAsync_WhenStreamIsSlowButAlive_RearmsWatchdogPerReadAndCompletes()
    {
        var payload = Repeat('A', 600);
        _httpFactory.HandlerFor("Download").Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new TrickleStream(payload, chunkSize: 40, delay: TimeSpan.FromMilliseconds(50))),
        });
        var dest = Path.Combine(_temp.Path, "slow.bin");
        var sut = new DownloadService(_httpFactory, _options, TimeSpan.FromMilliseconds(500));

        var result = await sut.DownloadAsync(DownloadUrl, dest);

        result.Outcome.ShouldBe(DownloadOutcome.Success);
        File.ReadAllBytes(dest).ShouldBe(payload);
    }

    private const string DownloadUrl = "https://download.test/file";

    private static byte[] Repeat(char c, int count) => Enumerable.Repeat((byte)c, count).ToArray();

    private async Task<string> ArrangePausedDownloadAsync(
        DownloadService sut,
        byte[] chunk,
        Action<HttpResponseMessage>? configureInitial,
        Func<HttpRequestMessage, HttpResponseMessage> onResume)
    {
        var phase = 0;
        var initialStream = new ChunkThenBlockStream(chunk);
        _httpFactory.HandlerFor("Download").Respond(req =>
        {
            phase++;
            if (phase == 1)
            {
                var resp = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StreamContent(initialStream),
                };
                configureInitial?.Invoke(resp);
                return resp;
            }

            return onResume(req);
        });

        var dest = Path.Combine(_temp.Path, "game.zip");
        using var cts = new CancellationTokenSource();

        var download = sut.DownloadAsync(DownloadUrl, dest, ct: cts.Token);

        await initialStream.Blocked.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await cts.CancelAsync();

        var paused = await download;

        paused.Outcome.ShouldBe(DownloadOutcome.Cancelled);
        File.Exists(dest + ".part").ShouldBeTrue();
        new FileInfo(dest + ".part").Length.ShouldBe(chunk.Length);

        return dest;
    }

    [Fact]
    public async Task DownloadAsync_WhenResumingUnchangedResource_SendsIfRangeAndAppendsRemainder()
    {
        var chunk = Repeat('A', 100);
        var remainder = Repeat('B', 100);
        var sut = CreateSut();
        HttpRequestMessage? resumeRequest = null;

        var dest = await ArrangePausedDownloadAsync(
            sut,
            chunk,
            initial => { initial.Headers.ETag = new EntityTagHeaderValue("\"v1\""); initial.Content.Headers.ContentLength = 200; },
            req =>
            {
                resumeRequest = req;
                var resp = new HttpResponseMessage(HttpStatusCode.PartialContent)
                {
                    Content = new ByteArrayContent(remainder),
                };
                resp.Content.Headers.ContentRange = new ContentRangeHeaderValue(100, 199, 200);
                return resp;
            });

        var result = await sut.DownloadAsync(DownloadUrl, dest);

        result.Outcome.ShouldBe(DownloadOutcome.Success);
        resumeRequest.ShouldNotBeNull();
        resumeRequest!.Headers.Range.ShouldNotBeNull();
        resumeRequest.Headers.IfRange.ShouldNotBeNull();
        File.ReadAllBytes(dest).ShouldBe([.. chunk, .. remainder]);
        File.Exists(dest + ".part").ShouldBeFalse();
        File.Exists(dest + ".part.meta").ShouldBeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DownloadAsync_WhenResumeRangeDoesNotMatchPartial_DiscardsItAndRestarts(bool wrongTotal)
    {
        var chunk = Repeat('A', 100);
        var remainder = Repeat('B', 100);
        var freshContent = Repeat('F', 200);
        var sut = CreateSut();
        var requests = 0;

        var dest = await ArrangePausedDownloadAsync(
            sut,
            chunk,
            initial => { initial.Headers.ETag = new EntityTagHeaderValue("\"v1\""); initial.Content.Headers.ContentLength = 200; },
            req =>
            {
                requests++;
                if (req.Headers.Range is null)
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(freshContent) };

                var resp = new HttpResponseMessage(HttpStatusCode.PartialContent)
                {
                    Content = new ByteArrayContent(remainder),
                };
                resp.Content.Headers.ContentRange = wrongTotal
                    ? new ContentRangeHeaderValue(100, 199, 201)
                    : new ContentRangeHeaderValue(0, 99, 200);
                return resp;
            });

        var result = await sut.DownloadAsync(DownloadUrl, dest);

        result.Outcome.ShouldBe(DownloadOutcome.Success);
        requests.ShouldBe(2);
        File.ReadAllBytes(dest).ShouldBe(freshContent);
        File.Exists(dest + ".part").ShouldBeFalse();
        File.Exists(dest + ".part.meta").ShouldBeFalse();
    }

    [Fact]
    public async Task DownloadAsync_WhenResumeMetadataExceedsByteLimit_RestartsWithoutRange()
    {
        var destination = _temp.Combine("demo.zip");
        var partial = DownloadPathUtils.GetPartFilePath(destination);
        var metadata = DownloadPathUtils.GetMetaFilePath(partial);
        const string saved = """{"ETag":"\"v1\"","TotalBytes":200}""";
        await File.WriteAllBytesAsync(partial, Repeat('A', 100));
        await File.WriteAllTextAsync(metadata, saved.PadRight(2 * 1024 * 1024 + 1));
        var freshContent = Repeat('F', 200);
        var handler = _httpFactory.HandlerFor("Download").Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(freshContent)
        });

        var result = await CreateSut().DownloadAsync(DownloadUrl, destination);

        result.Outcome.ShouldBe(DownloadOutcome.Success);
        handler.Requests.ShouldHaveSingleItem().Headers.Range.ShouldBeNull();
        (await File.ReadAllBytesAsync(destination)).ShouldBe(freshContent);
        File.Exists(metadata).ShouldBeFalse();
    }

    [Fact]
    public async Task DownloadAsync_WhenFreshRequestKeepsReceiving206_FailsWithoutLeavingPartialArtifacts()
    {
        var requests = 0;
        _httpFactory.HandlerFor("Download").Respond(req =>
        {
            requests++;
            req.Headers.Range.ShouldBeNull();
            return new HttpResponseMessage(HttpStatusCode.PartialContent)
            {
                Content = new ByteArrayContent(Repeat('X', 100)),
            };
        });
        var dest = Path.Combine(_temp.Path, "unsolicited-206.bin");
        var sut = CreateSut();

        var result = await sut.DownloadAsync(DownloadUrl, dest);

        result.Outcome.ShouldBe(DownloadOutcome.Failed);
        requests.ShouldBe(3);
        File.Exists(dest).ShouldBeFalse();
        File.Exists(dest + ".part").ShouldBeFalse();
        File.Exists(dest + ".part.meta").ShouldBeFalse();
    }

    [Fact]
    public async Task DownloadAsync_WhenRetryStarts_ReportsZeroSpeedWhileKeepingResumedProgress()
    {
        var chunk = Repeat('A', 100);
        var sut = CreateSut();
        var dest = await ArrangePausedDownloadAsync(
            sut,
            chunk,
            initial => { initial.Headers.ETag = new EntityTagHeaderValue("\"v1\""); initial.Content.Headers.ContentLength = 200; },
            _ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(new BlockingStream()),
            });
        var progress = Substitute.For<IProgress<DownloadProgressInfo>>();
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromMilliseconds(50));

        var result = await sut.DownloadAsync(DownloadUrl, dest, progress, cts.Token);

        result.Outcome.ShouldBe(DownloadOutcome.Cancelled);
        progress.Received(1).Report(Arg.Is<DownloadProgressInfo>(p =>
            p.BytesPerSecond == 0 && p.TotalBytes == 200 && p.DownloadedBytes == 100 && p.Percent == 50));
    }

    [Fact]
    public async Task DownloadAsync_WhenResumingChangedResource_ServerReturns200_RewritesWithoutCorruption()
    {
        var chunk = Repeat('A', 100);
        var newContent = Repeat('C', 150);
        var sut = CreateSut();

        var dest = await ArrangePausedDownloadAsync(
            sut,
            chunk,
            initial => { initial.Headers.ETag = new EntityTagHeaderValue("\"v1\""); initial.Content.Headers.ContentLength = 200; },
            _ =>
            {
                var resp = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(newContent),
                };
                resp.Headers.ETag = new EntityTagHeaderValue("\"v2\"");
                return resp;
            });

        var result = await sut.DownloadAsync(DownloadUrl, dest);

        result.Outcome.ShouldBe(DownloadOutcome.Success);
        File.ReadAllBytes(dest).ShouldBe(newContent);
    }

    [Fact]
    public async Task DownloadAsync_WhenResuming416AndSizeMatches_TreatsPartialAsComplete()
    {
        var chunk = Repeat('A', 100);
        var sut = CreateSut();

        var dest = await ArrangePausedDownloadAsync(
            sut,
            chunk,
            initial => { initial.Headers.ETag = new EntityTagHeaderValue("\"v1\""); initial.Content.Headers.ContentLength = 100; },
            _ => new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable));

        var result = await sut.DownloadAsync(DownloadUrl, dest);

        result.Outcome.ShouldBe(DownloadOutcome.Success);
        File.ReadAllBytes(dest).ShouldBe(chunk);
        File.Exists(dest + ".part").ShouldBeFalse();
    }

    [Fact]
    public async Task DownloadAsync_WhenResuming416AndSizeMismatch_DiscardsPartialAndRestarts()
    {
        var chunk = Repeat('A', 100);
        var freshContent = Repeat('D', 200);
        var sut = CreateSut();

        var dest = await ArrangePausedDownloadAsync(
            sut,
            chunk,
            initial => { initial.Headers.ETag = new EntityTagHeaderValue("\"v1\""); initial.Content.Headers.ContentLength = 200; },
            req =>
            {
                if (req.Headers.Range is not null)
                    return new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable);

                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(freshContent) };
            });

        var result = await sut.DownloadAsync(DownloadUrl, dest);

        result.Outcome.ShouldBe(DownloadOutcome.Success);
        File.ReadAllBytes(dest).ShouldBe(freshContent);
    }

    [Fact]
    public async Task DownloadAsync_WhenResumingWithoutValidator_DoesNotSendRangeAndRestarts()
    {
        var chunk = Repeat('A', 100);
        var freshContent = Repeat('E', 120);
        var sut = CreateSut();
        HttpRequestMessage? resumeRequest = null;

        var dest = await ArrangePausedDownloadAsync(
            sut,
            chunk,
            configureInitial: null,
            req =>
            {
                resumeRequest = req;
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(freshContent) };
            });

        var result = await sut.DownloadAsync(DownloadUrl, dest);

        result.Outcome.ShouldBe(DownloadOutcome.Success);
        resumeRequest.ShouldNotBeNull();
        resumeRequest!.Headers.Range.ShouldBeNull();
        File.ReadAllBytes(dest).ShouldBe(freshContent);
    }

    private sealed class ChunkThenBlockStream(byte[] chunk) : Stream
    {
        private readonly byte[] _chunk = chunk;
        private bool _sent;

        public TaskCompletionSource Blocked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            if (!_sent)
            {
                _sent = true;
                var n = Math.Min(_chunk.Length, buffer.Length);
                _chunk.AsMemory(0, n).CopyTo(buffer);
                return n;
            }

            Blocked.TrySetResult();
            await Task.Delay(Timeout.Infinite, ct).ConfigureAwait(false);
            return 0;
        }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class TrickleStream(byte[] data, int chunkSize, TimeSpan delay) : Stream
    {
        private int _pos;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => data.Length;
        public override long Position { get => _pos; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            if (_pos >= data.Length) return 0;
            await Task.Delay(delay, ct).ConfigureAwait(false);
            var n = Math.Min(chunkSize, Math.Min(data.Length - _pos, buffer.Length));
            data.AsMemory(_pos, n).CopyTo(buffer);
            _pos += n;
            return n;
        }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Fact]
    public async Task DownloadAsync_WhenRedirectHostIsDisallowed_FailsImmediatelyWithoutRetrying()
    {
        var inner = new FakeHttpMessageHandler().Respond(_ =>
        {
            var redirect = new HttpResponseMessage(HttpStatusCode.Found);
            redirect.Headers.TryAddWithoutValidation("Location", "https://evil.example/game.zip");
            return redirect;
        });
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("Download").Returns(_ =>
            new HttpClient(new AllowedHostRedirectHandler(new AllowedHosts(["download.test"])) { InnerHandler = inner }));
        var sut = new DownloadService(factory, _options);
        var dest = _temp.Combine("disallowed-redirect.zip");

        var result = await sut.DownloadAsync("https://download.test/game.zip", dest);

        result.Outcome.ShouldBe(DownloadOutcome.Failed);
        inner.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task FetchSpecialVersionConfigAsync_WhenRedirectHostIsDisallowed_ReturnsNetworkErrorWithoutLoggingKey()
    {
        const string key = "SECR-1234-ABCD-5678-WXYZ";
        var inner = new FakeHttpMessageHandler().Respond(_ =>
        {
            var redirect = new HttpResponseMessage(HttpStatusCode.Found);
            redirect.Headers.TryAddWithoutValidation("Location", $"https://evil.example/{key}/game.config");
            return redirect;
        });
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("Content").Returns(_ =>
            new HttpClient(new AllowedHostRedirectHandler(new AllowedHosts(["download.test"])) { InnerHandler = inner }));
        var sut = new DownloadService(factory, _options);
        var logged = new List<string>();
        using var capture = Logs.Capture((_, line) => logged.Add(line));

        var result = await sut.FetchSpecialVersionConfigAsync(key);

        result.Outcome.ShouldBe(SpecialVersionConfigOutcome.NetworkError);
        inner.Requests.Count.ShouldBe(1);
        logged.ShouldNotBeEmpty();
        logged.ShouldAllBe(line => !line.Contains(key, StringComparison.Ordinal));
    }

    private sealed class BlockingStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => long.MaxValue;
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) { Thread.Sleep(Timeout.Infinite); return 0; }
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            await Task.Delay(Timeout.Infinite, ct).ConfigureAwait(false);
            return 0;
        }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}

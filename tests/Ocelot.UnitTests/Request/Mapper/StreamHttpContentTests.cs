using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Request.Mapper;
using Xunit;

namespace Ocelot.UnitTests.Request.Mapper;

/// <summary>
/// Tests for <see cref="StreamHttpContent"/>.
/// </summary>
public class StreamHttpContentTests
{
    [Fact]
    public void Constructor_WithNullContext_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new StreamHttpContent(null);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("context");
    }

    [Fact]
    public void Constructor_WithValidContext_ShouldCreateInstance()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream();

        // Act
        var content = new StreamHttpContent(context);

        // Assert
        content.Should().NotBeNull();
    }

    [Fact]
    public void TryComputeLength_WithContentLength_ShouldReturnTrue()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var body = System.Text.Encoding.UTF8.GetBytes("test body");
        context.Request.Body = new MemoryStream(body);
        context.Request.ContentLength = body.Length;
        var content = new StreamHttpContent(context);

        // Act
        var result = content.Headers.ContentLength;

        // Assert
        result.Should().Be(body.Length);
    }

    [Fact]
    public void TryComputeLength_WithNoContentLength_ShouldReturnFalse()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream();
        context.Request.ContentLength = null;
        var content = new StreamHttpContent(context);

        // Act
        var result = content.Headers.ContentLength;

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task SerializeToStreamAsync_ShouldCopyBodyToOutputStream()
    {
        // Arrange
        var bodyContent = System.Text.Encoding.UTF8.GetBytes("hello world");
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        var content = new StreamHttpContent(context);
        var outputStream = new MemoryStream();

        // Act
        await content.CopyToAsync(outputStream);

        // Assert
        outputStream.ToArray().Should().BeEquivalentTo(bodyContent);
    }

    [Fact]
    public async Task SerializeToStreamAsync_WithSmallBody_ShouldCopyCorrectly()
    {
        // Arrange
        var bodyContent = new byte[] { 1, 2, 3, 4, 5 };
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        var content = new StreamHttpContent(context);
        var outputStream = new MemoryStream();

        // Act
        await content.CopyToAsync(outputStream);

        // Assert
        outputStream.ToArray().Should().BeEquivalentTo(bodyContent);
    }

    [Fact]
    public async Task SerializeToStreamAsync_WithLargeBody_ShouldCopyCorrectly()
    {
        // Arrange - body larger than default buffer size (65536)
        var bodyContent = new byte[100000];
        new Random(42).NextBytes(bodyContent);
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        var content = new StreamHttpContent(context);
        var outputStream = new MemoryStream();

        // Act
        await content.CopyToAsync(outputStream);

        // Assert
        outputStream.ToArray().Should().BeEquivalentTo(bodyContent);
    }

    [Fact]
    public async Task SerializeToStreamAsync_WithEmptyBody_ShouldProduceEmptyOutput()
    {
        // Arrange
        var bodyContent = Array.Empty<byte>();
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = 0;
        var content = new StreamHttpContent(context);
        var outputStream = new MemoryStream();

        // Act
        await content.CopyToAsync(outputStream);

        // Assert
        outputStream.ToArray().Should().BeEmpty();
    }

    [Fact]
    public async Task SerializeToStreamAsync_WithUnknownLength_ShouldCopyBodyCorrectly()
    {
        // Arrange
        var bodyContent = System.Text.Encoding.UTF8.GetBytes("streaming content");
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = null; // Unknown length
        var content = new StreamHttpContent(context);
        var outputStream = new MemoryStream();

        // Act
        await content.CopyToAsync(outputStream);

        // Assert
        outputStream.ToArray().Should().BeEquivalentTo(bodyContent);
    }

    [Fact]
    public async Task SerializeToStreamAsync_WithCancellationToken_ShouldRespectCancellation()
    {
        // Arrange
        var context = new DefaultHttpContext();
        // Use a slow stream that yields control
        var slowStream = new SlowStream();
        context.Request.Body = slowStream;
        context.Request.ContentLength = 100; // Use positive content length
        var content = new StreamHttpContent(context);
        var outputStream = new MemoryStream();
        var cts = new CancellationTokenSource();
        cts.Cancel(); // Cancel immediately

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => content.CopyToAsync(outputStream, cts.Token));
    }

    [Fact]
    public void CreateContentReadStreamAsync_ShouldThrowNotImplementedException()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream();
        var content = new StreamHttpContent(context);

        // Act & Assert - ReadAsStreamAsync internally calls CreateContentReadStreamAsync
        // This should throw NotImplementedException
        var act = () => content.ReadAsStreamAsync();

        act.Should().ThrowAsync<NotImplementedException>();
    }

    [Fact]
    public async Task SerializeToStreamAsync_WithExactBufferSizeBody_ShouldCopyCorrectly()
    {
        // Arrange - body exactly at default buffer size (65536)
        var bodyContent = new byte[65536];
        new Random(42).NextBytes(bodyContent);
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        var content = new StreamHttpContent(context);
        var outputStream = new MemoryStream();

        // Act
        await content.CopyToAsync(outputStream);

        // Assert
        outputStream.ToArray().Should().BeEquivalentTo(bodyContent);
    }

    [Fact]
    public async Task SerializeToStreamAsync_WithBinaryContent_ShouldPreserveData()
    {
        // Arrange - binary content with all byte values
        var bodyContent = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            bodyContent[i] = (byte)i;
        }
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        var content = new StreamHttpContent(context);
        var outputStream = new MemoryStream();

        // Act
        await content.CopyToAsync(outputStream);

        // Assert
        outputStream.ToArray().Should().BeEquivalentTo(bodyContent);
    }

    [Fact]
    public void UnknownLength_Constant_ShouldBeNegativeOne()
    {
        // Assert
        StreamHttpContent.UnknownLength.Should().Be(-1);
    }

    [Fact]
    public void TryComputeLength_WhenContentLengthIsUnknown_ShouldReturnNullContentLength()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(new byte[] { 1, 2, 3 });
        context.Request.ContentLength = null;
        var content = new StreamHttpContent(context);

        // Act
        var result = content.Headers.ContentLength;

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task CopyToAsync_MultipleTimesWithRewindableStream_ShouldWorkEachTime()
    {
        // Arrange
        var bodyContent = System.Text.Encoding.UTF8.GetBytes("rewindable content");
        var context = new DefaultHttpContext();
        var memoryStream = new MemoryStream(bodyContent);
        context.Request.Body = memoryStream;
        context.Request.ContentLength = bodyContent.Length;
        var content = new StreamHttpContent(context);

        // First copy
        var outputStream1 = new MemoryStream();
        await content.CopyToAsync(outputStream1);

        // Rewind the source stream
        memoryStream.Position = 0;

        // Second copy with new content instance
        var content2 = new StreamHttpContent(context);
        var outputStream2 = new MemoryStream();
        await content2.CopyToAsync(outputStream2);

        // Assert both copies worked
        outputStream1.ToArray().Should().BeEquivalentTo(bodyContent);
        outputStream2.ToArray().Should().BeEquivalentTo(bodyContent);
    }

    [Fact]
    public async Task SerializeToStreamAsync_ShouldHandleJSONContent()
    {
        // Arrange
        var jsonContent = "{\"name\":\"test\",\"value\":123}";
        var bodyContent = System.Text.Encoding.UTF8.GetBytes(jsonContent);
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        var content = new StreamHttpContent(context);
        var outputStream = new MemoryStream();

        // Act
        await content.CopyToAsync(outputStream);

        // Assert
        var result = System.Text.Encoding.UTF8.GetString(outputStream.ToArray());
        result.Should().Be(jsonContent);
    }

    [Fact]
    public async Task SerializeToStreamAsync_ShouldHandleXMLContent()
    {
        // Arrange
        var xmlContent = "<?xml version=\"1.0\"?><root><item>value</item></root>";
        var bodyContent = System.Text.Encoding.UTF8.GetBytes(xmlContent);
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        var content = new StreamHttpContent(context);
        var outputStream = new MemoryStream();

        // Act
        await content.CopyToAsync(outputStream);

        // Assert
        var result = System.Text.Encoding.UTF8.GetString(outputStream.ToArray());
        result.Should().Be(xmlContent);
    }

    /// <summary>
    /// A slow stream for testing cancellation.
    /// </summary>
    private class SlowStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Flush() { }

        public override int Read(byte[] buffer, int offset, int count)
        {
            Thread.Sleep(100);
            return 0;
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(100, cancellationToken);
            return 0;
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}

using ExpenseApp.Application.Services;
using FluentAssertions;

namespace ExpenseApp.UnitTests.Services;

public sealed class ReceiptValidatorTests
{
    private readonly ReceiptValidator _sut = new();

    [Fact]
    public void Validate_NullFile_BelowThreshold_ReturnsNull()
    {
        var result = _sut.Validate(null, 10m, 25m);
        result.Should().BeNull();
    }

    [Fact]
    public void Validate_NullFile_AboveThreshold_ReturnsError()
    {
        var result = _sut.Validate(null, 100m, 25m);
        result.Should().Contain("receipt");
    }

    [Fact]
    public void Validate_InvalidType_ReturnsError()
    {
        var file = new ReceiptFile(Stream.Null, "application/exe", 1024);
        var result = _sut.Validate(file, 10m, 25m);
        result.Should().Contain("JPEG");
    }

    [Fact]
    public void Validate_ValidPdf_ReturnsNull()
    {
        var file = new ReceiptFile(Stream.Null, "application/pdf", 1024);
        var result = _sut.Validate(file, 10m, 25m);
        result.Should().BeNull();
    }

    [Fact]
    public void Validate_ValidJpeg_ReturnsNull()
    {
        var file = new ReceiptFile(Stream.Null, "image/jpeg", 1024);
        var result = _sut.Validate(file, 10m, 25m);
        result.Should().BeNull();
    }

    [Fact]
    public void Validate_ValidPng_ReturnsNull()
    {
        var file = new ReceiptFile(Stream.Null, "image/png", 1024);
        var result = _sut.Validate(file, 10m, 25m);
        result.Should().BeNull();
    }

    [Fact]
    public void Validate_ZeroByteFile_ReturnsError()
    {
        var file = new ReceiptFile(Stream.Null, "image/jpeg", 0);
        var result = _sut.Validate(file, 10m, 25m);
        result.Should().Contain("empty");
    }

    [Fact]
    public void Validate_ExactlyFiveMBFile_ReturnsNull()
    {
        var file = new ReceiptFile(Stream.Null, "image/png", 5 * 1024 * 1024);
        var result = _sut.Validate(file, 10m, 25m);
        result.Should().BeNull();
    }

    [Fact]
    public void Validate_FiveMBPlusOneByte_ReturnsError()
    {
        var file = new ReceiptFile(Stream.Null, "image/png", 5 * 1024 * 1024 + 1);
        var result = _sut.Validate(file, 10m, 25m);
        result.Should().Contain("5 MB");
    }
}

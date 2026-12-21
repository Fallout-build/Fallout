using System;
using System.IO;
using FluentAssertions;
using Xunit;

namespace Fallout.Testing;

public class SnapshotSpecs : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("fallout-snapshot-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void Identical_text_passes()
    {
        // Arrange
        File.WriteAllText(Path.Combine(_directory, "sample.verified.txt"), "a:\n  b: 1\n");

        // Act
        var act = () => Snapshot.Verify("a:\r\n  b: 1", fileName: "sample", directory: _directory);

        // Assert
        act.Should().NotThrow();
    }

    [Theory]
    [InlineData("a:\n    b: 1")]
    [InlineData("a:\n  b: 1  ")]
    public void Whitespace_only_difference_fails(string actual)
    {
        // Arrange
        File.WriteAllText(Path.Combine(_directory, "sample.verified.txt"), "a:\n  b: 1\n");

        // Act
        var act = () => Snapshot.Verify(actual, fileName: "sample", directory: _directory);

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("*sample.verified.txt differs*");
        File.ReadAllText(Path.Combine(_directory, "sample.received.txt")).Should().Be(actual + "\n");
    }
}

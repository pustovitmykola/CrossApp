using Core.Configuration;
using Core.Domain;
using Core.Dto;
using Core.Events;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

public class ConfigurationTests
{
    [Fact]
    public void ResolveFullPath_RelativeDataPath_IsCombinedWithBaseDirectory()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "app-base");
        var options = new StorageOptions { DataPath = "data", FileName = "catalog.json" };

        var expected = Path.GetFullPath(Path.Combine(baseDir, "data", "catalog.json"));

        Assert.Equal(expected, options.ResolveFullPath(baseDir));
    }

    [Fact]
    public void ResolveFullPath_RootedDataPath_IgnoresBaseDirectory()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "app-base");
        var rooted = Path.Combine(Path.GetTempPath(), "elsewhere");
        var options = new StorageOptions { DataPath = rooted };

        var path = options.ResolveFullPath(baseDir);

        Assert.Equal(Path.GetFullPath(Path.Combine(rooted, "catalog.json")), path);
        Assert.DoesNotContain("app-base", path);
    }

    [Fact]
    public void IssueCopy_UsesConfiguredLoanDays()
    {
        var svc = new LendingService(new FakeStore(), null, loanDays: 7);
        LendingChangedEventArgs? issued = null;
        svc.Changed += (_, e) => { if (e.Kind == LendingChangeKind.CopyIssued) issued = e; };
        var day = new DateOnly(2026, 11, 26);
        var copy = svc.AddBook(Dtos.Isbn1);

        svc.IssueCopy("L-1", copy.Id, "R-01", day);

        Assert.NotNull(issued);
        Assert.Equal(day.AddDays(7), issued!.DueDate);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void LendingService_WithNonPositiveLoanDays_ThrowsArgumentOutOfRange(int days)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LendingService(new FakeStore(), null, days));
    }

    [Fact]
    public void JsonFile_WriteThenRead_RoundTrips_AndLeavesNoTmpFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"crossapp-{Guid.NewGuid():N}");
        var path = Path.Combine(dir, "books.json");
        try
        {
            var data = new List<BookDto> { new("B-1", "9780132350884", "Кобзар", 1840, "Тарас Шевченко") };

            JsonFile.Write(path, data);
            var back = JsonFile.Read<List<BookDto>>(path);
            var text = File.ReadAllText(path);

            Assert.Equal(data, back!);
            Assert.False(File.Exists(JsonFile.TempPath(path)));
            Assert.Contains("Кобзар", text);
            Assert.DoesNotContain("\\u04", text);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void JsonFile_Read_CorruptFile_ThrowsDomainException()
    {
        var path = Path.Combine(Path.GetTempPath(), $"bad-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, "{ not json");
            Assert.Throws<DomainException>(() => JsonFile.Read<List<BookDto>>(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
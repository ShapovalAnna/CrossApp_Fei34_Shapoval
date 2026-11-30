using Core.Configuration;
using Core.Domain;
using Core.Dto;
using Core.Storage;

namespace Core.Tests;

public class StorageTests
{
    // Шлях у тимчасовій теці, якої ще не існує (вкладена тека перевіряє автостворення).
    private static string TempFile() =>
        Path.Combine(Path.GetTempPath(), $"crossapp-{Guid.NewGuid():N}", "nested", "catalog.json");

    // Видаляє лише тимчасову тека цього тесту.
    private static void Cleanup(string file)
    {
        var root = Path.GetDirectoryName(Path.GetDirectoryName(file))!;
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void ResolveFullPath_RelativeDataPath_IsBuiltFromBaseDirectory()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "crossapp-base");
        var storage = new StorageOptions { DataPath = "data", FileName = "x.json" };

        Assert.Equal(Path.GetFullPath(Path.Combine(baseDir, "data", "x.json")), storage.ResolveFullPath(baseDir));
    }

    [Fact]
    public void ResolveFullPath_AbsoluteDataPath_IgnoresBaseDirectory()
    {
        var abs = Path.Combine(Path.GetTempPath(), "crossapp-abs");
        var storage = new StorageOptions { DataPath = abs, FileName = "x.json" };

        Assert.Equal(Path.GetFullPath(Path.Combine(abs, "x.json")), storage.ResolveFullPath("anything"));
    }

    [Fact]
    public void Store_Add_CreatesMissingDirectory_AndFileCanBeReadBack()
    {
        var file = TempFile();
        try
        {
            new FileBookCopyStore(file).Add(BookCopy.Create("B-1", "978-966-03-5548-1"));

            var loaded = new FileBookCopyStore(file).List();     // новий екземпляр читає з диска

            Assert.Equal("B-1", Assert.Single(loaded).Id);
        }
        finally { Cleanup(file); }
    }

    [Fact]
    public void Store_Flush_LeavesNoTmpFile()
    {
        var file = TempFile();
        try
        {
            new FileBookCopyStore(file).Add(BookCopy.Create("B-1", "978-966-03-5548-1"));

            Assert.True(File.Exists(file));
            Assert.False(File.Exists(file + ".tmp"));            // .tmp переміщено на місце основного файлу
        }
        finally { Cleanup(file); }
    }

    [Fact]
    public void JsonFile_WriteAtomic_KeepsCyrillicReadable()
    {
        var file = TempFile();
        try
        {
            JsonFile.WriteAtomic(file, new[] { new EditionDto("978-1", "Кобзар", "Шевченко", 1840, 2) });

            var text = File.ReadAllText(file);

            Assert.Contains("Кобзар", text);
            Assert.DoesNotContain("\\u", text);                  // немає послідовностей \uXXXX
        }
        finally { Cleanup(file); }
    }

    [Fact]
    public void Store_CorruptedJson_ThrowsInvalidDataException()
    {
        var file = TempFile();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, "[ { \"id\": ");

            Assert.Throws<InvalidDataException>(() => new FileBookCopyStore(file).List());
        }
        finally { Cleanup(file); }
    }
}
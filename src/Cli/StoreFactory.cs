//лаб5 додаткове3  Фабрика StoreFactory.Create(args)
//вибір сховища
//Файл лежить у Cli, щоб Core не знав конкретних сховищ.
using Core.Configuration;
using Core;
using Core.Abstractions;
using Core.Storage;

namespace Cli;
//Composition root
public static class StoreFactory
{
        public static IBookCopyStore Create(string[] args, StorageOptions storage)   // ЛАБ 9: шлях приходить із конфігурації
    {
        string dataPath = storage.ResolveFullPath(AppContext.BaseDirectory);
    return args.Contains("--file")
        ? new FileBookCopyStore(dataPath)
        : new InMemoryBookCopyStore(SampleData.BookCopies());
    }
}
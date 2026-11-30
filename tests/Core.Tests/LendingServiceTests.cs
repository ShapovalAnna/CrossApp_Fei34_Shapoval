using Core.Domain;
using Core.Events;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

public class LendingServiceTests
{
    // Arrange, спільний для всіх тестів: порожнє сховище в пам'яті + один доданий примірник
    private static (LendingService Service, BookCopy Copy) Arrange()
    {
        var service = new LendingService(new InMemoryBookCopyStore());
        var copy = service.AddBook("978-966-03-5548-1");
        return (service, copy);
    }

    [Fact]
    public void IssueCopy_MarksCopyAsIssued()
    {
        var (service, copy) = Arrange();

        service.IssueCopy(copy.Id);

        Assert.True(service.Find(copy.Id)!.IsIssued);
    }

    [Fact]
    public void IssueCopy_Twice_ThrowsDomainException()
    {
        var (service, copy) = Arrange();
        service.IssueCopy(copy.Id);

        var ex = Assert.Throws<DomainException>(() => service.IssueCopy(copy.Id));

        Assert.Contains("вже виданий", ex.Message);
    }

    [Fact]
    public void IssueCopy_UnknownId_ThrowsDomainException()
    {
        var (service, _) = Arrange();

        Assert.Throws<DomainException>(() => service.IssueCopy("NOPE"));
    }

    [Fact]
    //Тест на подію
    public void IssueCopy_RaisesChangedEvent()
    {
        var (service, copy) = Arrange();//один примірник
        var raised = new List<LendingChangedEventArgs>();
        service.Changed += (_, e) => raised.Add(e);   // підписуємось ПІСЛЯ AddBook, щоб бачити лише видачу

        service.IssueCopy(copy.Id, "R-1", new DateOnly(2026, 2, 1));

        var e = Assert.Single(raised); //подія одна
        Assert.Equal(LendingChangeKind.CopyIssued, e.Kind);
        Assert.Equal(copy.Id, e.CopyId);
        Assert.Equal("R-1", e.ReaderId);
    }
}
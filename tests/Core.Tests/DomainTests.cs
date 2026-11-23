using Core.Domain;
using Core.Reports;

namespace Core.Tests;

public class DomainTests
{
    [Fact]
    public void BookCopy_Create_EmptyIsbn_ThrowsArgumentException()
    {
        // некоректний аргумент, це ArgumentException, а не DomainException
        Assert.Throws<ArgumentException>(() => BookCopy.Create("B-1", ""));
    }

    [Fact]
    public void BookCopy_Return_WhenNotIssued_ThrowsDomainException()
    {
        var copy = BookCopy.Create("B-1", "978-966-03-5548-1");

        Assert.Throws<DomainException>(() => copy.Return());
    }

    [Fact]
    public void Loan_Close_Twice_ThrowsDomainException()
    {
        var copy = BookCopy.Create("B-1", "978-966-03-5548-1");
        var loan = Loan.Open("L-1", copy, "R-1", TestData.Start);
        loan.Close(TestData.Start.AddDays(3), copy);

        // повторне закриття: Closed -> Closed заборонено
        Assert.Throws<DomainException>(() => loan.Close(TestData.Start.AddDays(4), copy));
    }

    [Fact]
    public void Totals_EmptySource_ReturnsZeros_WithoutThrowing()
    {
        var result = ReportService.Totals([]);

        Assert.Equal((0, 0, 0d, 0), result);               // порожнє джерело: Average не викликається
    }
}
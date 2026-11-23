using Core.Reports;

namespace Core.Tests;

public class ReportServiceTests
{
    // Одна відкрита видача від 01.01.2026, термін 14 днів, тобто дедлайн 15.01.
    // Прострочена лише якщо today СТРОГО пізніше за дедлайн.
    [Theory]
    [InlineData(5, 0)]    // 6 січня: ще в строк
    [InlineData(14, 0)]   // 15 січня: це сам дедлайн, не прострочено (межа)
    [InlineData(15, 1)]   // 16 січня: прострочено на 1 день
    public void Overdue_CountsOnlyLoansPastDueDate(int daysAfterIssue, int expectedCount)
    {
        var loans = new[] { TestData.MakeLoan("L-1", "R-1") };
        var today = TestData.Start.AddDays(daysAfterIssue);

        var result = ReportService.Overdue(loans, today);

        Assert.Equal(expectedCount, result.Count);
    }

    [Fact]
    public void TopReaders_IsDeterministic_EvenWhenInputOrderChanges()
    {
        var straight = TestData.Loans();
        var reversed = TestData.Loans();
        reversed.Reverse();                            // той самий набір, зворотний порядок

        var a = ReportService.TopReaders(straight, 2);
        var b = ReportService.TopReaders(reversed, 2);

        Assert.Equal(a, b);                            // records порівнюються за значенням
        Assert.Equal(new ReaderLoanLine("R-1", 2, 2), a[0]);   // порівну з R-2, але R-1 раніше за алфавітом
        Assert.Equal(new ReaderLoanLine("R-2", 2, 1), a[1]);
    }
}
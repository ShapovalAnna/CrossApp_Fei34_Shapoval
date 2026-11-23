using Core.Domain;
using Core.Dto;

namespace Core.Tests;

// Спільні тестові дані. Дати задані явно, тому результат не залежить від поточної дати.
internal static class TestData
{
    public static readonly DateTime Start = new(2026, 1, 1);

    // Створює видачу через LoanDto (мінуючи Open, який вимагає живий BookCopy).
    // open: true = не повернена, false = повернена через 3 дні
    public static Loan MakeLoan(string id, string readerId, bool open = true, DateTime? issuedOn = null)
    {
        var issued = issuedOn ?? Start;
        return Loan.FromDto(new LoanDto(id, "C-" + id, readerId, issued, open ? null : issued.AddDays(3)));
    }

    // R-2: 2 видачі (1 відкрита), R-1: 2 видачі (обидві відкриті), R-3: 1 видача.
    // У R-1 і R-2 порівну видач, тому порядок у топі визначає другий ключ (ThenBy за ReaderId).
    public static List<Loan> Loans() =>
    [
        MakeLoan("L-1", "R-2"),
        MakeLoan("L-2", "R-2", open: false),
        MakeLoan("L-3", "R-1"),
        MakeLoan("L-4", "R-1"),
        MakeLoan("L-5", "R-3", open: false),
    ];
}
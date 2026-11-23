namespace Core;

// ЛАБ 8: виняток для порушень бізнес-правил (примірник уже виданий, запису немає, поганий запис в імпорті).
// Некоректні аргументи лишаються ArgumentException, технічні помилки (файл, JSON) це IOException/JsonException.
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception inner) : base(message, inner) { }
}
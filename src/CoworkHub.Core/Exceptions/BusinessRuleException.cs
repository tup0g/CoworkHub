namespace CoworkHub.Core.Exceptions;

/// <summary>Порушення правила бізнес-логіки. Field — назва поля форми, до якого належить помилка.</summary>
public class BusinessRuleException : Exception
{
    public string Field { get; }

    public BusinessRuleException(string field, string message) : base(message)
    {
        Field = field;
    }
}

/// <summary>Сутність із вказаним ідентифікатором не знайдено.</summary>
public class EntityNotFoundException : Exception
{
    public EntityNotFoundException(string entity, int id) : base($"{entity} з id={id} не знайдено") { }
}

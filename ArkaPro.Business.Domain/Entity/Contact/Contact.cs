using ArkaPro.Business.Domain.Exceptions;

namespace ArkaPro.Business.Domain.Entity.Contact;

public class Contact
{
    public Guid Id { get; private set; }
    public ContactType Type { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public bool IsPrimary { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Contact() { }

    public static Contact CreateEmail(string email, bool isPrimary = false)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new DomainException("O e-mail informado é inválido.");

        return new Contact
        {
            Id        = Guid.NewGuid(),
            Type      = ContactType.Email,
            Value     = email.Trim().ToLowerInvariant(),
            IsPrimary = isPrimary,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void UpdateValue(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("O contato não pode ser vazio.");

        Value     = Type == ContactType.Email ? value.Trim().ToLowerInvariant() : value.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public static Contact CreatePhone(string phone, bool isPrimary = false)
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new DomainException("O telefone não pode ser vazio.");

        return new Contact
        {
            Id        = Guid.NewGuid(),
            Type      = ContactType.Phone,
            Value     = phone.Trim(),
            IsPrimary = isPrimary,
            CreatedAt = DateTime.UtcNow
        };
    }
}

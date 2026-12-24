using ArkaPro.Business.Domain.Exceptions;

namespace ArkaPro.Business.Domain.Entity.Document;

public class Document
{
    public Guid Id { get; private set; }
    public DocumentType Type { get; private set; }
    public string Number { get; private set; } = string.Empty;
    public bool IsPrimary { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Document() { }

    public static Document Create(string number, DocumentType type, bool isPrimary = false)
    {
        if (string.IsNullOrWhiteSpace(number))
            throw new DomainException("O número do documento é obrigatório.");

        return new Document
        {
            Id        = Guid.NewGuid(),
            Type      = type,
            Number    = number.Trim(),
            IsPrimary = isPrimary,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(string number, DocumentType type)
    {
        if (string.IsNullOrWhiteSpace(number))
            throw new DomainException("O número do documento é obrigatório.");

        Number    = number.Trim();
        Type      = type;
        UpdatedAt = DateTime.UtcNow;
    }
}

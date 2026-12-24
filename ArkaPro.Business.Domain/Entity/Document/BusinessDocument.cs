namespace ArkaPro.Business.Domain.Entity.Document;

public class BusinessDocument
{
    public Guid BusinessId { get; private set; }
    public Business.Business? Business { get; private set; }
    public Guid DocumentId { get; private set; }
    public Document? Document { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private BusinessDocument() { }

    public static BusinessDocument Create(Guid businessId, Document document) =>
        new()
        {
            BusinessId = businessId,
            DocumentId = document.Id,
            Document   = document,
            CreatedAt  = DateTime.UtcNow,
        };
}

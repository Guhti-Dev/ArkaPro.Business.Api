using Microsoft.EntityFrameworkCore;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Domain.Interfaces;
using ArkaPro.Business.Infrastructure.Persistence;

namespace ArkaPro.Business.Infrastructure.Repositories;

/// <summary>Documento único em todo o sistema: empresas (aqui) e pessoas (Customer), como era no banco único.</summary>
public class DocumentRepository : IDocumentRepository
{
    private readonly AppDbContext _context;
    private readonly ICustomerService _customers;

    public DocumentRepository(AppDbContext context, ICustomerService customers)
    {
        _context   = context;
        _customers = customers;
    }

    public async Task<bool> IsDocumentExist(string documentNumber, CancellationToken cancellationToken) =>
        await _context.Documents.AnyAsync(d => d.Number == documentNumber, cancellationToken)
        || await _customers.DocumentExistsAsync(documentNumber, cancellationToken);
}

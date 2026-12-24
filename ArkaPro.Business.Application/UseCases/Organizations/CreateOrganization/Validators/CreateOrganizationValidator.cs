using FluentValidation;
using ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Contracts;
using ArkaPro.Business.Domain.Entity.Document;
using ArkaPro.Business.Domain.Interfaces;

namespace ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Validators;

/// <summary>Os nomes dos campos nos erros seguem o formulário de criação (Name, Address.City, Document.Number...).</summary>
public class CreateOrganizationValidator : AbstractValidator<CreateOrganizationCommand>
{
    public CreateOrganizationValidator(IDocumentRepository documents)
    {
        RuleFor(x => x.OrganizationId).NotEmpty();
        RuleFor(x => x.OwnerUserId).NotEmpty();
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Informe o nome da organização")
            .MaximumLength(200).WithMessage("O nome pode ter no máximo 200 caracteres");
        RuleFor(x => x.Type).IsInEnum().WithMessage("Tipo de organização inválido");

        RuleFor(x => x.Address).NotNull().WithMessage("Endereço é obrigatório");
        When(x => x.Address is not null, () =>
        {
            RuleFor(x => x.Address.PostalCode).NotEmpty().WithMessage("Informe o CEP").MaximumLength(20).OverridePropertyName("Address.PostalCode");
            RuleFor(x => x.Address.PublicPlace).NotEmpty().WithMessage("Informe a rua").MaximumLength(200).OverridePropertyName("Address.PublicPlace");
            RuleFor(x => x.Address.Number).NotEmpty().WithMessage("Informe o número").MaximumLength(20).OverridePropertyName("Address.Number");
            RuleFor(x => x.Address.City).NotEmpty().WithMessage("Informe a cidade").MaximumLength(100).OverridePropertyName("Address.City");
            RuleFor(x => x.Address.State).NotEmpty().WithMessage("Informe o estado").MaximumLength(50).OverridePropertyName("Address.State");
            RuleFor(x => x.Address.Country).NotEmpty().WithMessage("Informe o país").MaximumLength(50).OverridePropertyName("Address.Country");
        });

        When(x => x.Document is not null && !string.IsNullOrWhiteSpace(x.Document.Number), () =>
        {
            RuleFor(x => x.Document!.Type)
                .Equal(DocumentType.Cnpj).WithMessage("O documento da organização é o CNPJ")
                .OverridePropertyName("Document.Type");
            RuleFor(x => x.Document!.Number)
                .Cascade(CascadeMode.Stop)
                .MaximumLength(50)
                .MustAsync(async (n, ct) => !await documents.IsDocumentExist(n.Trim(), ct)).WithMessage("Este documento já está cadastrado")
                .OverridePropertyName("Document.Number");
        });
    }
}

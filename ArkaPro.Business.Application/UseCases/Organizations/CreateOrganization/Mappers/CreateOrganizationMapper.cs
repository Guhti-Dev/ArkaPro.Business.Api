using ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Contracts;
using ArkaPro.Business.Domain.Entity.Address;
using ArkaPro.Business.Domain.Entity.Document;
using ArkaPro.Business.Domain.Entity.OperationalUnit;
using ArkaPro.Business.Domain.Entity.Staff;
using BizProfile = ArkaPro.Business.Domain.Entity.Business.BusinessProfile;
using BusinessEntity = ArkaPro.Business.Domain.Entity.Business.Business;

namespace ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Mappers;

public static class CreateOrganizationMapper
{
    /// <summary>
    /// Empresa (com o id pedido), unidade principal e o vínculo de dono. O colaborador é um só por
    /// usuário: o que já existe ganha mais um vínculo; senão nasce agora.
    /// </summary>
    public static BusinessEntity ToBusiness(CreateOrganizationCommand command, Staff owner, bool isPrimary)
    {
        // O nome vive em BusinessProfile.Name; Business é só Id/Type/IsActive
        var business = BusinessEntity.Create(command.Type, command.OrganizationId);
        business.Profile = BizProfile.Create(business.Id, command.Name.Trim());

        // O endereço da empresa é o da unidade principal: uma instância ligada nas duas pontas
        var address = Address.Create(
            command.Address.PostalCode,
            command.Address.PublicPlace,
            command.Address.Number,
            command.Address.City,
            command.Address.State,
            command.Address.Country);
        business.BusinessAddresses.Add(BusinessAddress.Create(business.Id, address));

        if (command.Document is { } doc && !string.IsNullOrWhiteSpace(doc.Number))
            business.BusinessDocuments.Add(BusinessDocument.Create(business.Id, Document.Create(doc.Number.Trim(), doc.Type, isPrimary: true)));

        var unit = OperationalUnit.Create(business.Id, OperationalUnitType.Headquarters);
        unit.AssignAddress(address);
        business.OperationalUnits.Add(unit);

        owner.OperationalUnits.Add(StaffOperationalUnit.Create(owner, unit, StaffRole.Owner, isPrimary));
        return business;
    }
}

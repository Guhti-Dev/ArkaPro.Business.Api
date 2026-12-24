namespace ArkaPro.Business.Application.UseCases.BusinessProfile.UploadBusinessLogo.Contracts;

public record UploadBusinessLogoCommand(
    Guid   BusinessId,
    Stream Content,
    string FileName,
    string ContentType);

public record UploadBusinessLogoResult(string LogoUrl);

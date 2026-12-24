namespace ArkaPro.Business.Domain.Entity.Address;

public class Address
{
    public Guid Id { get; private set; }
    public string? PostalCode { get; private set; }
    public string? PublicPlace { get; private set; }
    public string? Number { get; private set; }
    public string? Complement { get; private set; }
    public string? Neighborhood { get; private set; }
    public string? City { get; private set; }
    public string? State { get; private set; }
    public string? Country { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Address() { }

    public static Address Create(
        string postalCode,
        string publicPlace,
        string number,
        string city,
        string state,
        string country,
        string? complement = null,
        string? neighborhood = null)
    {
        return new Address
        {
            Id           = Guid.NewGuid(),
            PostalCode   = postalCode.Trim(),
            PublicPlace  = publicPlace.Trim(),
            Number       = number.Trim(),
            Complement   = complement?.Trim(),
            Neighborhood = neighborhood?.Trim(),
            City         = city.Trim(),
            State        = state.Trim(),
            Country      = country.Trim(),
            CreatedAt    = DateTime.UtcNow
        };
    }

    public void Update(
        string? postalCode,
        string? publicPlace,
        string? number,
        string? complement,
        string? neighborhood,
        string? city,
        string? state)
    {
        PostalCode   = postalCode?.Trim();
        PublicPlace  = publicPlace?.Trim();
        Number       = number?.Trim();
        Complement   = complement?.Trim();
        Neighborhood = neighborhood?.Trim();
        City         = city?.Trim();
        State        = state?.Trim();
        UpdatedAt    = DateTime.UtcNow;
    }
}

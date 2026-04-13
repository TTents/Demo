using System;

namespace Acme.BookStore.Persons;

public class PersonDto
{
    public long Id { get; set; }
    public string? PersonCode { get; set; }
    public string Name { get; set; } = null!;
    public byte? Gender { get; set; }
    public DateTime? BirthDate { get; set; }
    public string? Nationality { get; set; }
    public string? IdCard { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public byte Status { get; set; }
    public DateTime CreatedTime { get; set; }
    public DateTime UpdatedTime { get; set; }
    public string? Remark { get; set; }
}

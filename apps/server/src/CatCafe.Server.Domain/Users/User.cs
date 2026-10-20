using System.ComponentModel.DataAnnotations;

namespace CatCafe.Server.Domain.Entities;

public class User : IEntity
{
    public Guid Id { get; set; }
    public string UserName { get; set; }
    [EmailAddress]
    public string Email { get; set; }
    public Guid[] Cats;
}

using CatCafe.Server.Domain.Common;

namespace CatCafe.Server.Domain.Maps;

public class Map : Entity<Guid>
{
    public string Name { get; private set; } = string.Empty;
    public int Height { get; private set; }
    public int Width { get; private set; }

    public Map(Guid id, string name, int width, int height) : base(id)
    {
        Name = !string.IsNullOrWhiteSpace(name) ? name : throw new ArgumentException("Map name cannot be empty.", nameof(name));
        Width = width > 0 ? width : throw new ArgumentException("Width must be greater than zero.", nameof(width));
        Height = height > 0 ? height : throw new ArgumentException("Height must be greater than zero.", nameof(height));
    }
}

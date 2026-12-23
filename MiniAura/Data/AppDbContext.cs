using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Pedido> Pedidos => Set<Pedido>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Pedido>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.TallerId);
            e.Property(p => p.Precio).HasPrecision(18, 2);
            e.Property(p => p.CustomFields).HasColumnType("jsonb");
        });
    }
}
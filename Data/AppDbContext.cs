using Microsoft.EntityFrameworkCore;
using FrigoMagicWPF.Models; // Pour qu'il trouve tes classes Recette et Ingredient

namespace FrigoMagicWPF.Data
{
    public class AppDbContext : DbContext
    {
        // On déclare les tables qu'on veut dans la base de données
        public DbSet<Recette> Recettes { get; set; }
        public DbSet<Ingredient> Ingredients { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // 🛑 CONFIGURATION MYSQL
            // Si tu utilises XAMPP par défaut : User=root; Password=; (laisser vide après le =)
            // Si tu as mis un mot de passe dans Workbench, mets-le après Password=
            string connectionString = "Server=localhost;Database=frigomagic_db;User=root;Password=VeriUltras@2006;";

            // On active le moteur MySQL
            optionsBuilder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
        }
    }
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

// CORRECTION : On met le bon nom de projet "FrigoMagicWPF"
namespace FrigoMagicWPF.Models
{
    public class Ingredient
    {
        [Key]
        public int Id { get; set; }

        

        // J'ajoute = ""; pour corriger les triangles jaunes (avertissements de null)
        public string Nom { get; set; } = "";
        public string Quantite { get; set; } = "";

        public int RecetteId { get; set; }

        [ForeignKey("RecetteId")]
        // Le ? rend la recette optionnelle pour éviter les bugs lors de la création
        public virtual Recette? Recette { get; set; }
    }
}

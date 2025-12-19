using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace FrigoMagicWPF.Models
{
    public class Recette
    {
        [Key]
        public int Id { get; set; }

       

        // On initialise avec = "" pour supprimer les avertissements jaunes
        public string Titre { get; set; } = "";
        public string Description { get; set; } = "";
        public int DureeMinutes { get; set; }
        public string ImageUrl { get; set; } = "";

        public virtual List<Ingredient> Ingredients { get; set; } = new List<Ingredient>();
    }
}

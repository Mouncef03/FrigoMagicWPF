using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using FrigoMagicWPF.Data;
using FrigoMagicWPF.Models;
using MaterialDesignThemes.Wpf;
using Microsoft.EntityFrameworkCore;

namespace FrigoMagicWPF
{
    public partial class MainWindow : Window
    {
        private AppDbContext _context;

        public List<Recette> MesRecettes { get; set; }

        public MainWindow()
        {
            try
            {
                InitializeComponent();

                _context = new AppDbContext();

                // C'est souvent ici que ça plante si MySQL est bloqué
                // _context.Database.EnsureDeleted(); // <--- Assure-toi que cette ligne est commentée si tu ne veux pas reset
                _context.Database.EnsureCreated();

                this.DataContext = this;

                ChargerDonneesUtilisateur();
                ChargerDonneesAdmin();
                ChargerDonneesRecettesAdmin();

                if (_context.Recettes.Any())
                    ComboRecettes.ItemsSource = _context.Recettes.ToList();
            }
            catch (Exception ex)
            {
                // LE PIÈGE : Si ça plante, ce message va s'afficher avec la raison exacte !
                MessageBox.Show("ERREUR AU DÉMARRAGE :\n" + ex.Message + "\n\n" + ex.InnerException?.Message);
            }
        }

        // --- PARTIE 1 : APPLICATION FRIGO ---

        // --- NOUVEAU : Méthode appelée quand on change d'onglet ---
        private void OnTabChanged(object sender, SelectionChangedEventArgs e)
        {
            // Si on clique sur le premier onglet (Index 0 = MON FRIGO)
            if (e.Source is TabControl tc && tc.SelectedIndex == 0)
            {
                // On force le rechargement de la liste pour voir les nouveaux ingrédients ajoutés
                ChargerDonneesUtilisateur();
            }
        }

        private void ChargerDonneesUtilisateur()
        {
            if (!_context.Ingredients.Any()) CreerDonneesDeTest();

            // On recharge la liste depuis la BDD à chaque fois
            // Le ToList() va chercher les dernières données, y compris celles ajoutées dans l'admin
            var ingredients = _context.Ingredients.ToList();

            ListeIngredients.Children.Clear(); // On vide l'ancienne liste

            foreach (var ingredient in ingredients)
            {
                CheckBox cb = new CheckBox();
                cb.Content = $"{ingredient.Nom} ({ingredient.Quantite})"; // J'ai ajouté la quantité pour plus de détails
                cb.Tag = ingredient;
                cb.Margin = new Thickness(0, 5, 0, 5);
                cb.FontSize = 16;
                ListeIngredients.Children.Add(cb);
            }
        }

        private void BtnRechercher_Click(object sender, RoutedEventArgs e)
        {
            ZoneRecettes.Children.Clear();
            List<string> monFrigo = new List<string>();

            // On récupère les noms des ingrédients cochés (en minuscules pour éviter les problèmes de casse)
            foreach (var element in ListeIngredients.Children)
            {
                if (element is CheckBox cb && cb.IsChecked == true)
                {
                    // On prend l'objet Ingrédient complet stocké dans le Tag pour être plus précis
                    if (cb.Tag is Ingredient ing)
                    {
                        monFrigo.Add(ing.Nom.ToLower());
                    }
                }
            }

            var toutesLesRecettes = _context.Recettes.Include(r => r.Ingredients).ToList();

            foreach (var recette in toutesLesRecettes)
            {
                // Logique de recherche simple : Si un ingrédient match, on affiche
                // (Tu pourras améliorer ça plus tard pour une correspondance exacte)
                bool estPossible = recette.Ingredients.Any(i => monFrigo.Contains(i.Nom.ToLower()));

                if (estPossible || monFrigo.Count == 0) AfficherRecette(recette);
            }
        }

        // --- PARTIE 2 : ADMINISTRATION ---

        private void ChargerDonneesAdmin()
        {
            _context.Ingredients.Load();
            GridAdminIngredients.ItemsSource = _context.Ingredients.Local.ToObservableCollection();
            MesRecettes = _context.Recettes.ToList();
        }

        private void BtnSauvegarderAdmin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _context.SaveChanges();
                GridAdminIngredients.IsReadOnly = true;
                MessageBox.Show("Modifications enregistrées avec succès !", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Erreur lors de la sauvegarde :\n{ex.Message}", "Erreur Critique", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // --- PARTIE 3 : CRUD ET ACTIONS ---

        private void BtnAjouterIngredient_Click(object sender, RoutedEventArgs e)
        {
            // 1. Vérification : Est-ce qu'une recette est sélectionnée ?
            if (ComboRecettes.SelectedValue == null)
            {
                MessageBox.Show("Veuillez choisir une recette dans la liste déroulante.", "Attention", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2. Vérification des champs texte
            if (string.IsNullOrWhiteSpace(TxtAjoutNom.Text) || string.IsNullOrWhiteSpace(TxtAjoutQuantite.Text))
            {
                MessageBox.Show("Veuillez remplir le nom et la quantité.", "Attention", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // 3. Création avec la ComboBox
                Ingredient nouvelIngredient = new Ingredient
                {
                    Nom = TxtAjoutNom.Text,
                    Quantite = TxtAjoutQuantite.Text,
                    // On récupère l'ID (SelectedValue) qui est un entier
                    RecetteId = (int)ComboRecettes.SelectedValue
                };

                // 4. Ajout et Sauvegarde
                _context.Ingredients.Add(nouvelIngredient);
                _context.SaveChanges();

                // 5. Rafraîchissement VISUEL du tableau Admin
                // Comme on utilise .Local, parfois il faut forcer le rafraîchissement si on ajoute via Add()
                GridAdminIngredients.Items.Refresh();

                // 6. Reset du formulaire
                TxtAjoutNom.Clear();
                TxtAjoutQuantite.Clear();
                ComboRecettes.SelectedIndex = -1; // Désélectionne la recette

                MessageBox.Show("Ingrédient ajouté !");
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Erreur lors de l'ajout : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSupprimerLigne_Click(object sender, RoutedEventArgs e)
        {
            Button bouton = (Button)sender;
            Ingredient ingredientASupprimer = (Ingredient)bouton.DataContext;

            var resultat = MessageBox.Show($"Voulez-vous vraiment supprimer : {ingredientASupprimer.Nom} ?",
                                           "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (resultat == MessageBoxResult.Yes)
            {
                _context.Ingredients.Remove(ingredientASupprimer);
                _context.SaveChanges();
                // Pas besoin de MessageBox ici, c'est plus fluide
            }
        }

        private void BtnModifierLigne_Click(object sender, RoutedEventArgs e)
        {
            GridAdminIngredients.IsReadOnly = false;

            var button = sender as Button;
            var ingredient = button.DataContext;

            GridAdminIngredients.SelectedItem = ingredient;
            GridAdminIngredients.UpdateLayout();
            GridAdminIngredients.ScrollIntoView(ingredient);

            var row = (DataGridRow)GridAdminIngredients.ItemContainerGenerator.ContainerFromItem(ingredient);
            if (row != null)
            {
                DataGridCellsPresenter presenter = GetVisualChild<DataGridCellsPresenter>(row);
                if (presenter != null)
                {
                    DataGridCell cell = (DataGridCell)presenter.ItemContainerGenerator.ContainerFromIndex(1);
                    if (cell != null)
                    {
                        cell.Focus();
                        GridAdminIngredients.BeginEdit();
                    }
                }
            }
        }

        // --- UTILITAIRES ---

        private void AfficherRecette(Recette recette)
        {
            Card carte = new Card
            {
                Width = 200,
                Height = 260, // On augmente un peu la hauteur pour l'image
                Margin = new Thickness(10),
                UniformCornerRadius = 10,
                Background = Brushes.White
            };

            StackPanel panel = new StackPanel();

            // 2. GESTION INTELLIGENTE DE L'IMAGE
            // Si on a une URL valide, on affiche l'image. Sinon, on garde l'icône.
            if (!string.IsNullOrEmpty(recette.ImageUrl) && Uri.IsWellFormedUriString(recette.ImageUrl, UriKind.Absolute))
            {
                try
                {
                    Image img = new Image();
                    // On charge l'image depuis internet
                    img.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(recette.ImageUrl));
                    img.Height = 120;
                    img.Stretch = Stretch.UniformToFill; // L'image remplit bien la zone

                    // On coupe les coins du haut pour faire joli (optionnel)
                    img.Clip = new RectangleGeometry { Rect = new Rect(0, 0, 200, 120), RadiusX = 10, RadiusY = 10 };

                    panel.Children.Add(img);
                }
                catch
                {
                    // En cas d'erreur de chargement, on remet l'icône
                    panel.Children.Add(CreerIconeParDefaut(recette));
                }
            }
            else
            {
                // Pas d'URL ? On met l'icône par défaut
                panel.Children.Add(CreerIconeParDefaut(recette));
            }

            // 3. Titre et Durée
            TextBlock titre = new TextBlock { Text = recette.Titre, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(5, 10, 5, 0), TextAlignment = TextAlignment.Center };
            TextBlock desc = new TextBlock { Text = $"{recette.DureeMinutes} min", Foreground = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) };

            panel.Children.Add(titre);
            panel.Children.Add(desc);

            carte.Content = panel;
            ZoneRecettes.Children.Add(carte);
        }



        // Petite fonction pour ne pas répéter le code de l'icône
        private UIElement CreerIconeParDefaut(Recette recette)
        {
            PackIcon icon = new PackIcon { Kind = PackIconKind.FoodVariant, Width = 50, Height = 50, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(10, 20, 10, 10), Foreground = Brushes.Black };
            if (recette.Titre.Contains("Pizza")) icon.Kind = PackIconKind.Pizza;
            if (recette.Titre.Contains("Burger")) icon.Kind = PackIconKind.Hamburger;
            return icon;
        }

        private void CreerDonneesDeTest()
        {
            // Ta logique de création de données de test
               Recette recetteTest = new Recette 
    { 
        Titre = "Recette Exemple", 
        DureeMinutes = 10,
        ImageUrl = "https://via.placeholder.com/150" // Une fausse image pour tester
    };
    
    _context.Recettes.Add(recetteTest);
    _context.SaveChanges(); // IMPORTANT : Cela génère l'ID de la recette (ex: ID = 1)

    // 2. ENSUITE : On crée l'ingrédient en le liant à cette recette
    var tomate = new Ingredient 
    { 
        Nom = "Tomate", 
        Quantite = "2",
        RecetteId = recetteTest.Id // <--- On utilise l'ID réel qui vient d'être créé
    };

    _context.Ingredients.Add(tomate);
    _context.SaveChanges();
        }

        private static T GetVisualChild<T>(Visual parent) where T : Visual
        {
            T child = default(T);
            int numVisuals = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < numVisuals; i++)
            {
                Visual v = (Visual)VisualTreeHelper.GetChild(parent, i);
                child = v as T;
                if (child == null)
                    child = GetVisualChild<T>(v);
                if (child != null)
                    break;
            }
            return child;
        }

        // ==============================================
        // GESTION CRUD DES RECETTES (NOUVEAU)
        // ==============================================

        private void ChargerDonneesRecettesAdmin()
        {
            // Charge les recettes en mémoire locale pour le DataGrid
            _context.Recettes.Load();
            GridAdminRecettes.ItemsSource = _context.Recettes.Local.ToObservableCollection();
        }

        private void BtnAjouterRecette_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtAjoutTitreRecette.Text) || string.IsNullOrWhiteSpace(TxtAjoutDureeRecette.Text))
            {
                MessageBox.Show("Veuillez remplir le titre et la durée.");
                return;
            }

            try
            {
                // On convertit la durée (string -> int)
                int duree = int.TryParse(TxtAjoutDureeRecette.Text, out int d) ? d : 0;

                var nouvelleRecette = new Recette
                {
                    Titre = TxtAjoutTitreRecette.Text,
                    DureeMinutes = duree,
                    // On ajoutera l'image plus tard ici
                    ImageUrl = TxtAjoutImageRecette.Text
                };

                _context.Recettes.Add(nouvelleRecette);
                _context.SaveChanges();

                // Rafraîchir
                GridAdminRecettes.Items.Refresh();

                // Mettre à jour la ComboBox des ingrédients (dans l'autre onglet)
                ComboRecettes.ItemsSource = _context.Recettes.ToList();

                GridAdminIngredients.ItemsSource = null;
                GridAdminIngredients.ItemsSource = _context.Ingredients.Local.ToObservableCollection();

                // Vider les champs
                TxtAjoutTitreRecette.Clear();
                TxtAjoutDureeRecette.Clear();
                TxtAjoutImageRecette.Clear();

                

                var contextActuel = this.DataContext;
                this.DataContext = null;
                this.DataContext = contextActuel;

                MessageBox.Show("Recette créée avec image !");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur : " + ex.Message);
            }
        }

        private void BtnModifierRecette_Click(object sender, RoutedEventArgs e)
        {
            // Même logique que pour les ingrédients
            GridAdminRecettes.IsReadOnly = false;

            var button = sender as Button;
            var recette = button.DataContext;

            GridAdminRecettes.SelectedItem = recette;
            GridAdminRecettes.UpdateLayout();
            GridAdminRecettes.ScrollIntoView(recette);

            var row = (DataGridRow)GridAdminRecettes.ItemContainerGenerator.ContainerFromItem(recette);
            if (row != null)
            {
                DataGridCellsPresenter presenter = GetVisualChild<DataGridCellsPresenter>(row);
                if (presenter != null)
                {
                    // Index 1 = Titre (0=ID)
                    DataGridCell cell = (DataGridCell)presenter.ItemContainerGenerator.ContainerFromIndex(1);
                    if (cell != null) { cell.Focus(); GridAdminRecettes.BeginEdit(); }
                }
            }
        }

        private void BtnSupprimerRecette_Click(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            var recette = (Recette)button.DataContext;

            // Attention : Supprimer une recette supprime aussi ses ingrédients si la cascade est activée, 
            // ou provoque une erreur si elle contient des ingrédients.
            // Pour l'instant on tente la suppression simple.

            if (MessageBox.Show($"Supprimer la recette '{recette.Titre}' ?", "Confirmer", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    _context.Recettes.Remove(recette);
                    _context.SaveChanges();

                    // Mettre à jour la ComboBox des ingrédients
                    ComboRecettes.ItemsSource = _context.Recettes.ToList();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Impossible de supprimer cette recette (elle contient peut-être des ingrédients ?)\n" + ex.Message);
                }
            }
        }

        private void BtnSauvegarderRecettes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _context.SaveChanges();
                GridAdminRecettes.IsReadOnly = true;

                // Mettre à jour la ComboBox des ingrédients
                ComboRecettes.ItemsSource = _context.Recettes.ToList();

                MessageBox.Show("Recettes sauvegardées !");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur : " + ex.Message);
            }
        }
    }
}
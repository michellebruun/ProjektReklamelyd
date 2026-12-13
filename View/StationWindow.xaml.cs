using ProjektReklamelyd.Models;
using ProjektReklamelyd.Services;
using ProjektReklamelyd.Services.Interfaces;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ProjektReklamelyd.View
{
    /// <summary>
    /// Funktion 2: Stationer og afspilning.
    /// Her kan medarbejderen oprette stationer, gendanne en playliste og afspille den.
    /// </summary>
    public partial class StationWindow : Window
    {
        private IStationService _stationService;
        private IPlaylisteService _playlisteService;

        // Alle stationer fra databasen. Vi gemmer dem her, så vi kan søge i dem.
        private List<Station> _alleStationer = new List<Station>();

        // Id på den station, der er i formularen. 0 betyder "ny station".
        private int _valgtStationId = 0;

        // Playlisten findes kun i hukommelsen - den kan altid laves igen.
        private List<PlaylisteNummer> _playliste = new List<PlaylisteNummer>();

        // Nummeret på den post, der spiller lige nu. -1 betyder "ingen".
        private int _aktuelIndex = -1;

        private MediaPlayer _afspiller = new MediaPlayer();
        private DispatcherTimer _afspillerTimer = new DispatcherTimer();
        private bool _paused = false;

        public StationWindow()
        {
            InitializeComponent();
            _stationService = new StationService();
            _playlisteService = new PlaylisteService();

            _afspiller.MediaOpened += Afspiller_MediaOpened;
            _afspiller.MediaEnded += Afspiller_MediaEnded;
            _afspiller.MediaFailed += Afspiller_MediaFailed;

            // Timeren opdaterer tidslinjen, mens der spilles
            _afspillerTimer.Interval = TimeSpan.FromMilliseconds(250);
            _afspillerTimer.Tick += Timer_Tick;

            try
            {
                VisStationer();
                VisGenrer();
                VisEmner();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kunne ikke hente data fra databasen:\n\n" + ex.Message +
                    "\n\nHar I kørt Database/Database.sql, og er connection string i appsettings.json rigtig?",
                    "Databasefejl", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            NulstilFormular();
        }

        // =====================================================================
        //  Listen med stationer
        // =====================================================================

        private void VisStationer()
        {
            _alleStationer = _stationService.GetAllStations();
            VisSoegeresultat();
        }

        // Viser de stationer, der passer til søgeteksten (navn, genre eller emne)
        private void VisSoegeresultat()
        {
            string soegetekst = txtSoeg.Text.Trim().ToLower();
            List<Station> resultat = new List<Station>();

            foreach (Station station in _alleStationer)
            {
                if (soegetekst == "" ||
                    station.Navn.ToLower().Contains(soegetekst) ||
                    station.GenrerTekst.ToLower().Contains(soegetekst) ||
                    station.EmnerTekst.ToLower().Contains(soegetekst))
                {
                    resultat.Add(station);
                }
            }

            dataGridStationer.ItemsSource = resultat;
        }

        private void TxtSoeg_TextChanged(object sender, TextChangedEventArgs e)
        {
            VisSoegeresultat();
        }

        // Når man klikker på en station, bliver den vist i formularen, så den kan redigeres
        private void DataGridStationer_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Station? station = dataGridStationer.SelectedItem as Station;
            if (station == null)
            {
                return;
            }

            // Playlisten hører til den station, der var valgt før
            RydPlayliste();

            _valgtStationId = station.StationId;
            txtOverskrift.Text = "Rediger station";
            txtNavn.Text = station.Navn;
            txtReklameHvert.Text = station.ReklameHvert == 0 ? "" : station.ReklameHvert.ToString();
            txtTaleindslagHvert.Text = station.TaleindslagHvert == 0 ? "" : station.TaleindslagHvert.ToString();
            txtIngenGentagelse.Text = station.IngenGentagelse == 0 ? "" : station.IngenGentagelse.ToString();

            VaelgGenrer(station.Genrer);
            VaelgEmner(station.Emner);

            knapSlet.IsEnabled = true;
            txtStatus.Text = "";
        }

        private void KnapNy_Click(object sender, RoutedEventArgs e)
        {
            NulstilFormular();
            txtStatus.Text = "";
        }

        // =====================================================================
        //  Formularen
        // =====================================================================

        // Tømmer formularen, så man kan tilføje en ny station
        private void NulstilFormular()
        {
            _valgtStationId = 0;
            dataGridStationer.SelectedItem = null;
            RydPlayliste();

            txtOverskrift.Text = "Ny station";
            txtNavn.Text = "";
            txtReklameHvert.Text = "";
            txtTaleindslagHvert.Text = "";
            txtIngenGentagelse.Text = "";
            listGenrer.SelectedItems.Clear();
            listEmner.SelectedItems.Clear();
            knapSlet.IsEnabled = false;
        }

        // Gem stationen (ny eller redigeret)
        private void KnapGem_Click(object sender, RoutedEventArgs e)
        {
            Station station = new Station();
            station.StationId = _valgtStationId;
            station.Navn = txtNavn.Text.Trim();
            station.ReklameHvert = LaesHeltal(txtReklameHvert.Text);
            station.TaleindslagHvert = LaesHeltal(txtTaleindslagHvert.Text);
            station.IngenGentagelse = LaesHeltal(txtIngenGentagelse.Text);
            station.Genrer = HentValgteGenrer();
            station.Emner = HentValgteEmner();

            try
            {
                string fejl = _stationService.ValidateStation(station);
                if (fejl != "")
                {
                    MessageBox.Show(fejl, "Stationen kan ikke gemmes", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _stationService.SaveStation(station);
                VisStationer();
                NulstilFormular();
                VaelgStation(station.StationId);
                txtStatus.Text = "\"" + station.Navn + "\" er gemt.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Stationen kunne ikke gemmes:\n\n" + ex.Message, "Databasefejl",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Slet den valgte station
        private void KnapSlet_Click(object sender, RoutedEventArgs e)
        {
            if (_valgtStationId == 0)
            {
                return;
            }

            string navn = txtNavn.Text;
            MessageBoxResult svar = MessageBox.Show("Vil du slette stationen \"" + navn + "\"?",
                "Slet station", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (svar == MessageBoxResult.Yes)
            {
                try
                {
                    _stationService.DeleteStation(_valgtStationId);
                    VisStationer();
                    NulstilFormular();
                    txtStatus.Text = "\"" + navn + "\" er slettet.";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Stationen kunne ikke slettes:\n\n" + ex.Message, "Databasefejl",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // =====================================================================
        //  Genrer og emner
        // =====================================================================

        private void VisGenrer()
        {
            listGenrer.ItemsSource = _stationService.GetAllMusikgenrer();
        }

        private void VisEmner()
        {
            listEmner.ItemsSource = _stationService.GetAllEmner();
        }

        // Sætter flueben ved de genrer, der står i listen "genrer"
        private void VaelgGenrer(List<Musikgenre> genrer)
        {
            listGenrer.SelectedItems.Clear();
            foreach (Musikgenre genreIListen in listGenrer.Items)
            {
                foreach (Musikgenre genre in genrer)
                {
                    if (genreIListen.MusikgenreId == genre.MusikgenreId)
                    {
                        listGenrer.SelectedItems.Add(genreIListen);
                    }
                }
            }
        }

        // Sætter flueben ved de emner, der står i listen "emner"
        private void VaelgEmner(List<Emne> emner)
        {
            listEmner.SelectedItems.Clear();
            foreach (Emne emneIListen in listEmner.Items)
            {
                foreach (Emne emne in emner)
                {
                    if (emneIListen.EmneId == emne.EmneId)
                    {
                        listEmner.SelectedItems.Add(emneIListen);
                    }
                }
            }
        }

        private List<Musikgenre> HentValgteGenrer()
        {
            List<Musikgenre> valgteGenrer = new List<Musikgenre>();
            foreach (Musikgenre genre in listGenrer.SelectedItems)
            {
                valgteGenrer.Add(genre);
            }
            return valgteGenrer;
        }

        private List<Emne> HentValgteEmner()
        {
            List<Emne> valgteEmner = new List<Emne>();
            foreach (Emne emne in listEmner.SelectedItems)
            {
                valgteEmner.Add(emne);
            }
            return valgteEmner;
        }

        // Vælger den station med det givne id i listen (bruges efter "Gem")
        private void VaelgStation(int stationId)
        {
            foreach (object element in dataGridStationer.Items)
            {
                Station station = (Station)element;
                if (station.StationId == stationId)
                {
                    dataGridStationer.SelectedItem = station;
                    dataGridStationer.ScrollIntoView(station);
                    return;
                }
            }
        }

        // Tomt felt eller tekst giver 0, og negative tal bliver 0
        private int LaesHeltal(string tekst)
        {
            int vaerdi;
            if (int.TryParse(tekst.Trim(), out vaerdi))
            {
                return Math.Max(0, vaerdi);
            }
            return 0;
        }

        // =====================================================================
        //  Playlisten
        // =====================================================================

        private void KnapGendan_Click(object sender, RoutedEventArgs e)
        {
            Station? station = dataGridStationer.SelectedItem as Station;
            if (station == null)
            {
                MessageBox.Show("Vælg en station i listen først.", "Gendan playliste",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                StopAfspilning();
                _playliste = _playlisteService.BygPlayliste(station);
                VisPlayliste();
                txtStatus.Text = "Playlisten er gendannet med " + _playliste.Count + " numre.";
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Gendan playliste", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Playlisten kunne ikke bygges:\n\n" + ex.Message, "Databasefejl",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void VisPlayliste()
        {
            Station? station = dataGridStationer.SelectedItem as Station;
            dataGridPlayliste.ItemsSource = null;
            dataGridPlayliste.ItemsSource = _playliste;
            txtPlaylisteOverskrift.Text = station != null ? "Playliste – " + station.Navn : "Playliste";
        }

        // Stopper afspilningen og tømmer playlisten (fx når man vælger en anden station)
        private void RydPlayliste()
        {
            StopAfspilning();
            _playliste = new List<PlaylisteNummer>();
            dataGridPlayliste.ItemsSource = null;
            txtPlaylisteOverskrift.Text = "Playliste";
        }

        // =====================================================================
        //  Afspilning
        // =====================================================================

        private void KnapAfspil_Click(object sender, RoutedEventArgs e)
        {
            if (_playliste.Count == 0)
            {
                MessageBox.Show("Der er ingen playliste endnu. Vælg en station, og tryk \"Gendan playliste\".",
                    "Afspil", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Hvis der er sat pause, fortsætter vi bare
            if (_paused && _aktuelIndex >= 0)
            {
                _afspiller.Play();
                _paused = false;
                _afspillerTimer.Start();
                return;
            }

            AfspilPost(_aktuelIndex >= 0 ? _aktuelIndex : 0);
        }

        private void KnapPause_Click(object sender, RoutedEventArgs e)
        {
            if (_aktuelIndex >= 0 && !_paused)
            {
                _afspiller.Pause();
                _paused = true;
                _afspillerTimer.Stop();
            }
        }

        private void KnapNaeste_Click(object sender, RoutedEventArgs e)
        {
            if (_playliste.Count == 0)
            {
                return;
            }
            AfspilPost(_aktuelIndex + 1);
        }

        private void KnapStop_Click(object sender, RoutedEventArgs e)
        {
            StopAfspilning();
            txtStatus.Text = "";
        }

        // Dobbeltklik på en linje i playlisten afspiller den
        private void DataGridPlayliste_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            PlaylisteNummer? nummer = dataGridPlayliste.SelectedItem as PlaylisteNummer;
            if (nummer != null)
            {
                AfspilPost(nummer.Nummer - 1);
            }
        }

        private void AfspilPost(int index)
        {
            if (index < 0 || index >= _playliste.Count)
            {
                StopAfspilning();
                txtStatus.Text = "Playlisten er slut. Tryk \"Gendan playliste\" for at lave en ny.";
                return;
            }

            PlaylisteNummer nummer = _playliste[index];

            if (!File.Exists(nummer.Lydfil.Filsti))
            {
                MessageBox.Show("Filen findes ikke længere:\n\n" + nummer.Lydfil.Filsti,
                    "Afspil", MessageBoxButton.OK, MessageBoxImage.Warning);
                StopAfspilning();
                return;
            }

            _aktuelIndex = index;
            _paused = false;

            _afspiller.Open(new Uri(nummer.Lydfil.Filsti));
            _afspiller.Play();
            _afspillerTimer.Start();

            VisNuvaerende();
            txtStatus.Text = "Afspiller \"" + nummer.Lydfil.Titel + "\" ...";
        }

        // Opdaterer afspiller-panelet, så det passer til det nummer, der spiller
        private void VisNuvaerende()
        {
            if (_aktuelIndex < 0 || _aktuelIndex >= _playliste.Count)
            {
                return;
            }

            PlaylisteNummer nummer = _playliste[_aktuelIndex];

            txtNuTitel.Text = nummer.Lydfil.Titel;
            txtNuType.Text = nummer.Lydfil.Type;
            txtNuKategori.Text = nummer.Lydfil.Type == "Jingle" ? "" : nummer.Lydfil.Kategori;
            SaetBadge(nummer.Lydfil.Type);

            if (_aktuelIndex + 1 < _playliste.Count)
            {
                txtNaeste.Text = _playliste[_aktuelIndex + 1].Lydfil.Titel;
            }
            else
            {
                txtNaeste.Text = "– (playlisten er slut)";
            }

            progressNu.Maximum = Math.Max(1, nummer.Lydfil.Varighed);
            progressNu.Value = 0;
            txtTid.Text = "0:00 / " + nummer.Lydfil.VarighedTekst;

            dataGridPlayliste.SelectedIndex = _aktuelIndex;
            dataGridPlayliste.ScrollIntoView(_playliste[_aktuelIndex]);
        }

        private void StopAfspilning()
        {
            _afspillerTimer.Stop();
            _afspiller.Stop();
            _afspiller.Close();
            _paused = false;
            _aktuelIndex = -1;

            badgeType.Background = new SolidColorBrush(Color.FromRgb(232, 238, 249));
            txtNuType.Foreground = new SolidColorBrush(Color.FromRgb(31, 58, 147));
            txtNuTitel.Text = "";
            txtNuType.Text = "";
            txtNuKategori.Text = "";
            txtNaeste.Text = "–";
            txtTid.Text = "";
            progressNu.Maximum = 1;
            progressNu.Value = 0;
            dataGridPlayliste.SelectedItem = null;
        }

        // Farver på mærkatet, så man hurtigt kan se, hvad der spiller
        private void SaetBadge(string type)
        {
            if (type == "Musik")
            {
                badgeType.Background = new SolidColorBrush(Color.FromRgb(219, 234, 254));
                txtNuType.Foreground = new SolidColorBrush(Color.FromRgb(29, 78, 216));
            }
            else if (type == "Reklame")
            {
                badgeType.Background = new SolidColorBrush(Color.FromRgb(254, 243, 199));
                txtNuType.Foreground = new SolidColorBrush(Color.FromRgb(180, 83, 9));
            }
            else if (type == "Taleindslag")
            {
                badgeType.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231));
                txtNuType.Foreground = new SolidColorBrush(Color.FromRgb(21, 128, 61));
            }
            else
            {
                badgeType.Background = new SolidColorBrush(Color.FromRgb(243, 232, 255));
                txtNuType.Foreground = new SolidColorBrush(Color.FromRgb(126, 34, 206));
            }
        }

        private void Afspiller_MediaOpened(object? sender, EventArgs e)
        {
            if (_afspiller.NaturalDuration.HasTimeSpan)
            {
                double total = _afspiller.NaturalDuration.TimeSpan.TotalSeconds;
                progressNu.Maximum = Math.Max(1, total);
                txtTid.Text = "0:00 / " + Tid(total);
            }
        }

        // Når lyden er spillet færdig, går vi videre til næste nummer
        private void Afspiller_MediaEnded(object? sender, EventArgs e)
        {
            AfspilPost(_aktuelIndex + 1);
        }

        private void Afspiller_MediaFailed(object? sender, ExceptionEventArgs e)
        {
            string filsti = _aktuelIndex >= 0 ? _playliste[_aktuelIndex].Lydfil.Filsti : "";
            StopAfspilning();
            MessageBox.Show("Lydfilen kunne ikke afspilles:\n\n" + e.ErrorException.Message +
                "\n\n" + filsti, "Afspil", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (_afspiller.NaturalDuration.HasTimeSpan)
            {
                double total = _afspiller.NaturalDuration.TimeSpan.TotalSeconds;
                double position = _afspiller.Position.TotalSeconds;

                progressNu.Maximum = Math.Max(1, total);
                progressNu.Value = position;
                txtTid.Text = Tid(position) + " / " + Tid(total);
            }
        }

        // Laver sekunder om til "minutter:sekunder", fx 65 bliver "1:05"
        private string Tid(double sekunder)
        {
            int heleSekunder = (int)Math.Round(sekunder);
            return (heleSekunder / 60) + ":" + (heleSekunder % 60).ToString("00");
        }

        // Stop lyden, når vinduet bliver lukket
        private void Window_Closed(object sender, EventArgs e)
        {
            _afspillerTimer.Stop();
            _afspiller.Close();
        }
    }
}

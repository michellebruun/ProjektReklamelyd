using ProjektReklamelyd.Models;
using ProjektReklamelyd.Repositories;
using ProjektReklamelyd.Repositories.Interfaces;
using ProjektReklamelyd.Services.Interfaces;

namespace ProjektReklamelyd.Services
{
    // Bygger en playliste ud fra en station.
    // Playlisten laves hver gang man trykker "Gendan playliste".
    public class PlaylisteService : IPlaylisteService
    {
        private ILydfilRepository _lydfilRepository;
        private Random _random = new Random();

        public PlaylisteService()
        {
            _lydfilRepository = new LydfilRepository();
        }

        public List<PlaylisteNummer> BygPlayliste(Station station)
        {
            List<Lydfil> alleLydfiler = _lydfilRepository.GetAll();

            List<int> genreIds = station.Genrer.Select(genre => genre.MusikgenreId).ToList();
            List<int> emneIds = station.Emner.Select(emne => emne.EmneId).ToList();

            // Musik vælges ud fra genre, reklamer og taleindslag ud fra emner
            List<Lydfil> sange = alleLydfiler.OfType<Musik>()
                .Where(musik => musik.Genre != null && genreIds.Contains(musik.Genre.MusikgenreId))
                .Cast<Lydfil>()
                .ToList();

            List<Lydfil> reklamer = alleLydfiler.OfType<Reklame>()
                .Where(reklame => reklame.Emner.Any(emne => emneIds.Contains(emne.EmneId)))
                .Cast<Lydfil>()
                .ToList();

            List<Lydfil> taleindslag = alleLydfiler.OfType<Taleindslag>()
                .Where(taleindslag => taleindslag.Emner.Any(emne => emneIds.Contains(emne.EmneId)))
                .Cast<Lydfil>()
                .ToList();

            // Jingler har ingen genre eller emner, så de bruges som fyld før hver reklame, taleindslag eller musik.
            List<Lydfil> jingler = alleLydfiler.OfType<Jingle>()
                .Cast<Lydfil>()
                .ToList();

            if (sange.Count == 0)
            {
                throw new InvalidOperationException(
                    "Der er ingen musik, der passer til stationens genrer. " +
                    "Tilføj musik i \"Administration og kategorisering af lydfiler\", " +
                    "eller vælg nogle andre genrer.");
            }

            // Sangene blandes, så playlisten ikke altid starter med den samme sang
            sange = sange.OrderBy(lydfil => _random.Next()).ToList();

            List<Lydfil> raekkefoelge = new List<Lydfil>();
            List<int> seneste = new List<int>();
            int antalUdenGentagelse = Math.Max(0, station.IngenGentagelse);

            Lydfil? aabningsJingle = Vaelg(jingler, seneste);
            if (aabningsJingle != null)
            {
                Tilfoej(raekkefoelge, aabningsJingle, seneste, antalUdenGentagelse);
            }

            for (int i = 0; i < sange.Count; i++)
            {
                // i = 3 betyder "efter 3 sange"
                bool reklameNu = station.ReklameHvert > 0 && i > 0 && i % station.ReklameHvert == 0;
                bool taleIndslagNu = station.TaleindslagHvert > 0 && i > 0 && i % station.TaleindslagHvert == 0;

                bool reklameIndsaettes = reklameNu && reklamer.Count > 0;
                bool taleIndsaettes = taleIndslagNu && taleindslag.Count > 0;

                if (reklameIndsaettes || taleIndsaettes)
                {
                    Lydfil? jingle = Vaelg(jingler, seneste);
                    if (jingle != null)
                    {
                        Tilfoej(raekkefoelge, jingle, seneste, antalUdenGentagelse);
                    }
                }

                if (reklameIndsaettes)
                {
                    Lydfil? reklame = Vaelg(reklamer, seneste);
                    if (reklame != null)
                    {
                        Tilfoej(raekkefoelge, reklame, seneste, antalUdenGentagelse);
                    }
                }

                if (taleIndsaettes)
                {
                    Lydfil? tale = Vaelg(taleindslag, seneste);
                    if (tale != null)
                    {
                        Tilfoej(raekkefoelge, tale, seneste, antalUdenGentagelse);
                    }
                }

                Tilfoej(raekkefoelge, sange[i], seneste, antalUdenGentagelse);
            }

            List<PlaylisteNummer> playliste = new List<PlaylisteNummer>();
            for (int i = 0; i < raekkefoelge.Count; i++)
            {
                playliste.Add(new PlaylisteNummer(i + 1, raekkefoelge[i]));
            }
            return playliste;
        }

        // Vælger en tilfældig lydfil og undgår de senest brugte, hvis der er andre muligheder.
        // Er der færre lydfiler i puljen end "ingen gentagelse", vælges den, der blev brugt for længst tid siden.
        private Lydfil? Vaelg(List<Lydfil> pulje, List<int> seneste)
        {
            if (pulje.Count == 0)
            {
                return null;
            }

            List<Lydfil> friske = pulje.Where(lydfil => !seneste.Contains(lydfil.LydfilId)).ToList();
            if (friske.Count > 0)
            {
                return friske[_random.Next(friske.Count)];
            }

            // Alle i puljen er brugt for nylig - tag den, der ligger længst tilbage i "seneste"
            Lydfil valgt = pulje[0];
            int tidligstePlads = int.MaxValue;

            foreach (Lydfil lydfil in pulje)
            {
                int plads = seneste.IndexOf(lydfil.LydfilId);
                if (plads >= 0 && plads < tidligstePlads)
                {
                    tidligstePlads = plads;
                    valgt = lydfil;
                }
            }

            return valgt;
        }

        private void Tilfoej(List<Lydfil> raekkefoelge, Lydfil lydfil, List<int> seneste, int antalUdenGentagelse)
        {
            raekkefoelge.Add(lydfil);
            seneste.Add(lydfil.LydfilId);

            while (seneste.Count > antalUdenGentagelse) // Hvis antalUdenGentagelse er over antallet af lydfiler kan vi fjerne den ældste.
            {
                seneste.RemoveAt(0);
            }
        }
    }
}

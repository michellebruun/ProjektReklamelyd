using System.Linq;

namespace ProjektReklamelyd.Models
{
    // En station er en "radiokanal" med genrer, emner og regler for playlisten
    public class Station
    {
        public int StationId { get; set; }
        public string Navn { get; set; } = "";

        // 0 betyder "aldrig". Negative tal rettes til 0 i StationService
        public int ReklameHvert { get; set; }
        public int TaleindslagHvert { get; set; }

        // Antal numre der mindst skal være mellem to ens lydfiler (0 = ingen regel)
        public int IngenGentagelse { get; set; }

        public List<Musikgenre> Genrer { get; set; } = new List<Musikgenre>();
        public List<Emne> Emner { get; set; } = new List<Emne>();

        // Tekster til listen med stationer
        public string GenrerTekst
        {
            get { return string.Join(", ", Genrer.Select(genre => genre.Navn)); }
        }

        public string EmnerTekst
        {
            get { return string.Join(", ", Emner.Select(emne => emne.Navn)); }
        }

        public string ReklameTekst
        {
            get { return ReklameHvert > 0 ? "hver " + ReklameHvert + "." : "aldrig"; }
        }

        public string TaleindslagTekst
        {
            get { return TaleindslagHvert > 0 ? "hver " + TaleindslagHvert + "." : "aldrig"; }
        }
    }
}

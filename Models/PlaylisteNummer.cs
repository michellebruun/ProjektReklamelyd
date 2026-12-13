namespace ProjektReklamelyd.Models
{
    // Et nummer i en stations playliste.
    public class PlaylisteNummer
    {
        public PlaylisteNummer(int nummer, Lydfil lydfil)
        {
            Nummer = nummer;
            Lydfil = lydfil;
        }

        public int Nummer { get; }
        public Lydfil Lydfil { get; }
    }
}

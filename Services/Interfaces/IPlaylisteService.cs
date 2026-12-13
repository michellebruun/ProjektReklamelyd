using ProjektReklamelyd.Models;

namespace ProjektReklamelyd.Services.Interfaces
{
    public interface IPlaylisteService
    {
        List<PlaylisteNummer> BygPlayliste(Station station);
    }
}

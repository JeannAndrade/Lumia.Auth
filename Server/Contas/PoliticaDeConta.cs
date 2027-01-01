namespace Server.Contas;

public static class PoliticaDeConta
{
    public const int TamanhoMinimoDaSenha = 10;
    public const int TentativasAntesDoBloqueio = 3;
    public static readonly TimeSpan DuracaoDoBloqueio = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan InatividadeMaximaDaSessao = TimeSpan.FromHours(8);
}

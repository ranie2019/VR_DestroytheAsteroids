using UnityEngine;
using Steamworks;

public class SteamScript : MonoBehaviour
{
    /// <summary>
    /// Nome (persona) da conta Steam logada. Fica vazio se a Steam não foi inicializada.
    /// Outros scripts podem ler daqui em vez de chamar a Steam de novo.
    /// </summary>
    public static string NomeDoJogador { get; private set; } = "";

    private void Start()
    {
        if (!SteamManager.Initialized)
        {
            Debug.LogWarning("SteamScript: a Steam não foi inicializada (cliente Steam fechado, steam_appid.txt ausente ou build sem suporte).");
            return;
        }

        string nomeSteam = SteamFriends.GetPersonaName();
        NomeDoJogador = nomeSteam;

        Debug.Log("Steam: logado como " + nomeSteam);
    }

    // Reseta o estático caso o "Enter Play Mode" esteja sem recarregar o domínio
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetarEstaticos()
    {
        NomeDoJogador = "";
    }
}
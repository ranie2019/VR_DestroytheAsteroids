using UnityEngine;
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
using Steamworks;
#endif

public class SteamScript : MonoBehaviour
{
    /// <summary>
    /// Nome (persona) da conta Steam logada. Fica vazio se a Steam n�o foi inicializada.
    /// Outros scripts podem ler daqui em vez de chamar a Steam de novo.
    /// </summary>
    public static string NomeDoJogador { get; private set; } = "";

    private void Start()
    {
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
        if (!SteamManager.Initialized)
        {
            Debug.LogWarning("SteamScript: a Steam n�o foi inicializada (cliente Steam fechado, steam_appid.txt ausente ou build sem suporte).");
            return;
        }

        string nomeSteam = SteamFriends.GetPersonaName();
        NomeDoJogador = nomeSteam;

        Debug.Log("Steam: logado como " + nomeSteam);
#endif
    }

    // Reseta o est�tico caso o "Enter Play Mode" esteja sem recarregar o dom�nio
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetarEstaticos()
    {
        NomeDoJogador = "";
    }
}
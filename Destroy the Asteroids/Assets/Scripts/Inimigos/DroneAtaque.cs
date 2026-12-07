using UnityEngine;

// Um drone de investida avisa, trava a mira e dispara uma única vez.
[DisallowMultipleComponent]
public class DroneAtaque : MonoBehaviour
{
    private const float DistanciaDeCarga = 1100f;
    private const float TempoDeAviso = 1.65f;
    private const float VelocidadeDoTiro = 580f;

    private DroneUfo voo;
    private AsteroidHit alvoDoJogador;
    private Transform jogador;
    private Transform cameraJogador;
    private PontoController placar;
    private GameObject prefabProjetil;
    private PopupController prefabAviso;
    private PopupController aviso;
    private Vector3 miraTravada;
    private float iniciarEm;
    private float dispararEm;
    private bool carregando;

    public void Configurar(DroneUfo drone, Transform alvo, Transform camera, PontoController rodada,
        GameObject projetil, PopupController marcador)
    {
        voo = drone;
        alvoDoJogador = drone.GetComponent<AsteroidHit>();
        jogador = alvo;
        cameraJogador = camera != null ? camera : alvo;
        placar = rodada;
        prefabProjetil = projetil;
        prefabAviso = marcador;
        iniciarEm = Time.time + Random.Range(2.2f, 4.2f);
    }

    private void Update()
    {
        if (jogador == null || placar == null || placar.RodadaEncerrada || alvoDoJogador == null
            || alvoDoJogador.EstaDestruido || alvoDoJogador.EstaCapturado)
        {
            enabled = false;
            return;
        }

        if (Time.time < iniciarEm) return;

        if (!carregando)
        {
            voo.DefinirAlvoDeInvestida(jogador);
            if ((jogador.position - transform.position).sqrMagnitude > DistanciaDeCarga * DistanciaDeCarga) return;

            miraTravada = cameraJogador.position;
            dispararEm = Time.time + TempoDeAviso;
            carregando = true;
            voo.DefinirAlvoDeInvestida(null);
            aviso = Instantiate(prefabAviso);
            aviso.ConfigurarAlerta("TARGETING", new Color(1f, 0.32f, 0.19f));
        }

        float distancia = Vector3.Distance(cameraJogador.position, transform.position);
        aviso.transform.position = transform.position + Vector3.up * Mathf.Max(18f, distancia * 0.027f);
        aviso.transform.localScale = Vector3.one * Mathf.Max(0.1f, distancia * 0.1f);

        if (Time.time < dispararEm) return;
        Disparar();
        enabled = false;
    }

    private void Disparar()
    {
        Vector3 direcao = miraTravada - transform.position;
        if (direcao.sqrMagnitude < 900f) return;

        direcao.Normalize();
        GameObject tiro = Instantiate(prefabProjetil, transform.position + direcao * 25f,
            Quaternion.LookRotation(direcao));
        tiro.transform.localScale = Vector3.one * 1.4f;
        if (tiro.TryGetComponent(out AutoDestroy movimento))
        {
            movimento.velocidade = VelocidadeDoTiro;
            movimento.lifeTime = 4f;
            movimento.DefinirDirecao(direcao);
            movimento.VincularARodada(placar);
        }
    }

    private void OnDisable()
    {
        if (voo != null) voo.DefinirAlvoDeInvestida(null);
        if (aviso != null) Destroy(aviso.gameObject);
    }
}

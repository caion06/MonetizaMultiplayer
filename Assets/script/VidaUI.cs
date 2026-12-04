using UnityEngine;

// Coloque este script no Canvas de CADA fase (ou em qualquer objeto sempre ativo da cena).
// Ele guarda as penas de vida que aparecem na tela e é atualizado pelos personagens.
public class VidaUI : MonoBehaviour
{
    public static VidaUI Instance;

    [System.Serializable]
    public class GrupoDePenas
    {
        public GameObject pena1; // a última que sobra (vida 1)
        public GameObject pena2;
        public GameObject pena3; // a primeira que some (vida 3 -> 2)
    }

    // [0] = penas do Jogador 1 (esquerda), [1] = penas do Jogador 2 (direita)
    public GrupoDePenas[] jogadores;

    private bool avisou;

    void Awake()
    {
        Instance = this;
    }

    public void Atualizar(int vaga, int vida)
    {
        if (jogadores == null || vaga < 0 || vaga >= jogadores.Length)
        {
            if (!avisou)
            {
                avisou = true;
                Debug.LogWarning($"[VidaUI] Não há grupo de penas para a vaga {vaga}. Preencha a lista 'Jogadores' (tamanho 2).");
            }
            return;
        }

        GrupoDePenas g = jogadores[vaga];
        if (g.pena1 != null) g.pena1.SetActive(vida >= 2);
        if (g.pena2 != null) g.pena2.SetActive(vida >= 3);
        if (g.pena3 != null) g.pena3.SetActive(vida >= 4);
    }
}
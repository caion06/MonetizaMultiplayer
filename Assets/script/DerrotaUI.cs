using UnityEngine;

// Coloque este script no Canvas (que fica sempre ativo) e
// arraste o painel de derrota para o campo "panel".
public class DerrotaUI : MonoBehaviour
{
    public static DerrotaUI Instance;
    public GameObject panel;

    void Awake()
    {
        Instance = this;
        if (panel != null) panel.SetActive(false);
    }

    public void Show()
    {
        if (panel != null) panel.SetActive(true);
    }

    // Ligue este método ao botão "Repetir" (OnClick) em QUALQUER fase.
    // Quem decide qual fase recarregar é o PlayerSpawner da própria fase (campo "Indice Da Fase").
    public void ClickRepetir()
    {
        // Acha o personagem controlado por ESTE computador e pede o reinício ao host
        foreach (Player p in FindObjectsByType<Player>(FindObjectsSortMode.None))
        {
            if (p.Object != null && p.Object.IsValid && p.Object.HasInputAuthority)
            {
                p.RPC_PedirReinicio();
                return;
            }
        }
    }

    // Mantido só para botões que já apontam para este nome: faz o mesmo que ClickRepetir()
    public void ClickRepetir2()
    {
        ClickRepetir();
    }

    // Ligue este método ao botão "Sair" (OnClick)
    public void ClickSair()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}